#!/usr/bin/env python3
"""Localhost/LAN integration smoke test for the real QuizSync TV2 server."""
import argparse
import json
import socket
import time


class TcpPeer:
    def __init__(self, sock):
        self.sock = sock
        self.buffer = b""

    def send(self, obj):
        self.sock.sendall((json.dumps(obj, ensure_ascii=False) + "\n").encode("utf-8"))

    def read(self, timeout=20):
        self.sock.settimeout(timeout)
        while b"\n" not in self.buffer:
            chunk = self.sock.recv(4096)
            if not chunk:
                raise RuntimeError("TCP server closed connection unexpectedly")
            self.buffer += chunk
        line, self.buffer = self.buffer.split(b"\n", 1)
        return json.loads(line.decode("utf-8"))

    def next(self, wanted, timeout=20):
        deadline = time.time() + timeout
        while time.time() < deadline:
            msg = self.read(max(0.001, deadline - time.time()))
            if msg.get("type") == "ERROR" and wanted != "ERROR":
                raise RuntimeError(f"Expected {wanted}, got ERROR: {msg.get('message')}")
            if msg.get("type") == wanted:
                return msg
        raise TimeoutError(f"Did not receive {wanted}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="127.0.0.1", help="Server IPv4; use LAN IP from client PC")
    ap.add_argument("--tcp", type=int, default=9121)
    ap.add_argument("--udp", type=int, default=9122)
    ap.add_argument("--room", default=None, help="Optional room code; defaults to a unique code per run")
    ap.add_argument("--drop-first-ack", action="store_true",
                    help="Use with a fresh server started with QUIZSYNC_TEST_DROP_FIRST_ACK=1")
    ap.add_argument("--full-match", action="store_true", help="Wait for all five questions and verify FINISH")
    args = ap.parse_args()
    args.room = args.room or ("M2" + str(int(time.time() * 1000))[-8:])

    c1 = TcpPeer(socket.create_connection((args.host, args.tcp), timeout=5))
    c2 = TcpPeer(socket.create_connection((args.host, args.tcp), timeout=5))
    try:
        c1.send({"type": "CREATE", "name": "SimPlayer-1", "roomId": args.room})
        w1 = c1.next("WELCOME")
        c1.send({"type": "CREATE", "name": "Rejected"})
        assert c1.next("ERROR", timeout=3).get("type") == "ERROR"
        c2.send({"type": "JOIN", "name": "SimPlayer-2", "roomId": args.room})
        w2 = c2.next("WELCOME")

        q1 = c1.next("QUESTION", timeout=25)
        q2 = c2.next("QUESTION", timeout=25)
        assert q1["questionId"] == q2["questionId"], "Clients received different question IDs"
        assert q1["text"] == q2["text"], "Clients received different question text"
        assert q1["gameId"] == q2["gameId"], "Clients received different game IDs"
        assert q1["options"] == q2["options"], "Clients received different answer options"

        # Both players use separate UDP sockets (distinct source ports, same host IP).
        u1 = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        u2 = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        u1.settimeout(5)
        u2.settimeout(5)

        def answer_payload(welcome, question, choice, seq):
            return {
                "type": "ANSWER", "roomId": welcome["roomId"],
                "sessionId": welcome["sessionId"], "playerId": welcome["playerId"],
                "gameId": question["gameId"], "questionId": question["questionId"],
                "choice": choice, "seq": seq,
            }

        # Estimate server clock from PING/PONG so this test also works across LAN machines
        # whose local system clocks are not perfectly aligned.
        t0 = time.time() * 1000
        c1.send({"type": "PING", "clientTimeMs": int(t0)})
        pong = c1.next("PONG", timeout=5)
        t1 = time.time() * 1000
        assert pong.get("clientTimeMs") == int(t0), f"PONG did not echo clientTimeMs: {pong}"
        server_offset_ms = pong["serverTimeMs"] - (t0 + t1) / 2

        def server_now_ms():
            return int(time.time() * 1000 + server_offset_ms)

        # If QUESTION arrives before startAtMs, verify the server rejects an early packet.
        now_ms = server_now_ms()
        early_tested = now_ms < q1["startAtMs"] - 20
        if early_tested:
            u1.sendto(json.dumps(answer_payload(w1, q1, "A", 1)).encode("utf-8"), (args.host, args.udp))
            early_ack = c1.next("ACK")
            assert early_ack.get("status") == "late", f"Expected late ACK before startAtMs, got {early_ack}"

        # A valid TCP session with a mismatched room must receive invalid ACK.
        wrong_room = answer_payload(w1, q1, "A", 90)
        wrong_room["roomId"] = "WRONG-ROOM"
        u1.sendto(json.dumps(wrong_room).encode("utf-8"), (args.host, args.udp))
        wrong_room_ack = c1.next("ACK", timeout=5)
        assert wrong_room_ack.get("status") == "invalid", f"Expected invalid ACK for wrong room, got {wrong_room_ack}"

        wrong_player = answer_payload(w1, q1, "A", 91)
        wrong_player["playerId"] = "not-this-session-player"
        u1.sendto(json.dumps(wrong_player).encode("utf-8"), (args.host, args.udp))
        wrong_player_ack = c1.next("ACK", timeout=5)
        assert wrong_player_ack.get("status") == "invalid", f"Expected invalid ACK for player/session mismatch, got {wrong_player_ack}"

        wrong_game = answer_payload(w1, q1, "A", 92)
        wrong_game["gameId"] = "wrong-game"
        u1.sendto(json.dumps(wrong_game).encode("utf-8"), (args.host, args.udp))
        wrong_game_ack = c1.next("ACK", timeout=5)
        assert wrong_game_ack.get("status") == "invalid", f"Expected invalid ACK for wrong game, got {wrong_game_ack}"

        # Wait until the server-authoritative start time before sending valid answers.
        wait_ms = q1["startAtMs"] + 30 - server_now_ms()
        if wait_ms > 0:
            time.sleep(wait_ms / 1000.0)

        seq1 = 2 if early_tested else 1
        payload1 = json.dumps(answer_payload(w1, q1, "A", seq1)).encode("utf-8")
        u1.sendto(payload1, (args.host, args.udp))
        # Keep client 2 idle until we know whose first ACK was suppressed.
        if args.drop_first_ack:
            try:
                c1.next("ACK", timeout=0.25)
            except socket.timeout:
                assert server_now_ms() < q1["deadlineMs"], "No time left for retry"
                u1.sendto(payload1, (args.host, args.udp))
            else:
                raise AssertionError("Expected server to suppress the first accepted ACK")
        ack1 = c1.next("ACK", timeout=3)
        u2.sendto(json.dumps(answer_payload(w2, q2, "B", 1)).encode("utf-8"), (args.host, args.udp))
        ack2 = c2.next("ACK", timeout=3)
        expected1 = "duplicate" if args.drop_first_ack else "accepted"
        for ack, expected_seq, question, status in ((ack1, seq1, q1, expected1), (ack2, 1, q2, "accepted")):
            assert ack.get("status") == status, f"Expected {status} ACK, got {ack}"
            assert ack.get("seq") == expected_seq, f"ACK Seq mismatch: {ack}"
            assert ack.get("questionId") == question["questionId"], f"ACK question mismatch: {ack}"

        # Resend the exact same seq: must be duplicate.
        same_seq_payload = answer_payload(w1, q1, "A", seq1)
        u1.sendto(json.dumps(same_seq_payload).encode("utf-8"), (args.host, args.udp))
        same_seq_ack = c1.next("ACK")
        assert same_seq_ack.get("status") == "duplicate", f"Expected duplicate ACK for same seq, got {same_seq_ack}"

        # Invalid choices are rejected before duplicate detection.
        malformed = answer_payload(w1, q1, "Z", seq1)
        u1.sendto(json.dumps(malformed).encode("utf-8"), (args.host, args.udp))
        assert c1.next("ACK", timeout=5).get("status") == "invalid", "Bad choice was treated as duplicate"

        # A lower sequence is invalid; it must not replace the accepted answer.
        lower_seq_payload = answer_payload(w1, q1, "B", max(0, seq1 - 1))
        u1.sendto(json.dumps(lower_seq_payload).encode("utf-8"), (args.host, args.udp))
        lower_seq_ack = c1.next("ACK")
        assert lower_seq_ack.get("status") == "invalid", f"Expected invalid ACK for decreasing seq, got {lower_seq_ack}"

        # Change seq but keep the same player/question: must still be duplicate.
        changed_seq_payload = answer_payload(w1, q1, "B", seq1 + 1)
        u1.sendto(json.dumps(changed_seq_payload).encode("utf-8"), (args.host, args.udp))
        changed_seq_ack = c1.next("ACK")
        assert changed_seq_ack.get("status") == "duplicate", f"Expected duplicate ACK for changed seq, got {changed_seq_ack}"

        result1 = c1.next("RESULT", timeout=25)
        result2 = c2.next("RESULT", timeout=25)
        for result, question, choice in ((result1, q1, "A"), (result2, q2, "B")):
            assert result.get("gameId") == question["gameId"], f"RESULT game mismatch: {result}"
            assert result.get("questionId") == question["questionId"], f"RESULT question mismatch: {result}"
            assert result.get("yourChoice") == choice, f"RESULT answer mismatch: {result}"
            expected_correct = choice == result.get("correctChoice")
            assert result.get("correct") is expected_correct, f"RESULT correctness mismatch: {result}"
            assert result.get("roundScore") == int(expected_correct), f"RESULT round score mismatch: {result}"
            assert result.get("score") == int(expected_correct), f"Unexpected first-round total score: {result}"

        print(f"[TEST] two clients same room={args.room}; same question={q1['questionId']}; UDP source ports distinct")
        print(f"[CLIENT-1] question={q1['questionId']} player=SimPlayer-1 seq={seq1} ACK={ack1.get('status')} sameSeq={same_seq_ack.get('status')} changedSeq={changed_seq_ack.get('status')} RESULT={result1.get('correct')} score={result1.get('score')}")
        print(f"[CLIENT-2] question={q2['questionId']} player=SimPlayer-2 seq=1 ACK={ack2.get('status')} RESULT={result2.get('correct')} score={result2.get('score')}")

        # The current question is closed after RESULT; a packet for it must be late.
        late_payload = answer_payload(w1, q1, "A", seq1 + 2)
        u1.sendto(json.dumps(late_payload).encode("utf-8"), (args.host, args.udp))
        late_ack = c1.next("ACK", timeout=5)
        assert late_ack.get("status") == "late", f"Expected late ACK after question close, got {late_ack}"

        # Wait for the next QUESTION, then prove a packet for the old question is invalid.
        next_q1 = c1.next("QUESTION", timeout=25)
        next_q2 = c2.next("QUESTION", timeout=25)
        assert next_q1["questionId"] == next_q2["questionId"]
        old_payload = answer_payload(w1, q1, "A", seq1 + 3)
        u1.sendto(json.dumps(old_payload).encode("utf-8"), (args.host, args.udp))
        old_ack = c1.next("ACK", timeout=5)
        assert old_ack.get("status") == "invalid", f"Expected invalid ACK for old question, got {old_ack}"

        print(f"[TEST] early={early_tested} wrongRoom=invalid wrongPlayer=invalid wrongGame=invalid lowerSeq=invalid sameSeq=duplicate changedSeq=duplicate afterClose=late oldQuestion=invalid")
        if args.full_match:
            # No further choices. Each player's total must stay at the first-round score.
            ids = {q1["questionId"]}
            for rnd in range(2, 6):
                if rnd > 2:
                    next_q1 = c1.next("QUESTION", timeout=25)
                    next_q2 = c2.next("QUESTION", timeout=25)
                assert next_q1 == next_q2 and next_q1["gameId"] == q1["gameId"]
                assert next_q1["questionId"] not in ids
                ids.add(next_q1["questionId"])
                for client, prior in ((c1, result1), (c2, result2)):
                    result = client.next("RESULT", timeout=25)
                    assert result["questionId"] == next_q1["questionId"]
                    assert result["score"] == prior["score"] and result["roundScore"] == 0
            finish = c1.next("FINISH", timeout=3)
            assert finish == c2.next("FINISH", timeout=3)
            assert finish.get("gameId") == q1["gameId"], "FINISH is missing the current gameId"
            assert {r["playerId"]: r["score"] for r in finish["ranking"]} == {
                w1["playerId"]: result1["score"], w2["playerId"]: result2["score"]}
            print("[TEST] 5 questions, matching FINISH gameId and scores")
        for client in (c1, c2):
            client.send({"type": "LEAVE"})
            assert client.next("LEAVE_ACK", timeout=3).get("status") == "ok"
        print("[TEST] invalid choice rejected, PING and LEAVE passed")
        u1.close(); u2.close()
    finally:
        c1.sock.close(); c2.sock.close()


if __name__ == "__main__":
    main()
