#!/usr/bin/env python3
"""Small localhost/LAN integration smoke test for QuizSync Server M1."""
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
            msg = self.read(max(1, deadline - time.time()))
            if msg.get("type") == wanted:
                return msg
        raise TimeoutError(f"Did not receive {wanted}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="127.0.0.1", help="Server IPv4; use LAN IP from client PC")
    ap.add_argument("--tcp", type=int, default=9121)
    ap.add_argument("--udp", type=int, default=9122)
    ap.add_argument("--room", default="M1TEST")
    args = ap.parse_args()

    c1 = TcpPeer(socket.create_connection((args.host, args.tcp), timeout=5))
    c2 = TcpPeer(socket.create_connection((args.host, args.tcp), timeout=5))
    try:
        c1.send({"type": "CREATE", "name": "SimPlayer-1", "roomId": args.room})
        w1 = c1.next("WELCOME")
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
        for udp, welcome, choice, seq in ((u1, w1, "A", 1), (u2, w2, "B", 1)):
            payload = {
                "type": "ANSWER", "roomId": welcome["roomId"],
                "sessionId": welcome["sessionId"], "playerId": welcome["playerId"],
                "gameId": q1["gameId"], "questionId": q1["questionId"],
                "choice": choice, "seq": seq,
            }
            udp.sendto(json.dumps(payload).encode("utf-8"), (args.host, args.udp))

        ack1 = c1.next("ACK")
        ack2 = c2.next("ACK")
        for ack, question in ((ack1, q1), (ack2, q2)):
            assert ack.get("status") == "accepted", f"Expected accepted ACK, got {ack}"
            assert ack.get("seq") == 1, f"ACK Seq mismatch: {ack}"
            assert ack.get("questionId") == question["questionId"], f"ACK question mismatch: {ack}"

        # Resend same player/question/Seq: must be ACK duplicate and never score twice.
        duplicate_payload = {
            "type": "ANSWER", "roomId": w1["roomId"],
            "sessionId": w1["sessionId"], "playerId": w1["playerId"],
            "gameId": q1["gameId"], "questionId": q1["questionId"],
            "choice": "A", "seq": 1,
        }
        u1.sendto(json.dumps(duplicate_payload).encode("utf-8"), (args.host, args.udp))
        duplicate_ack = c1.next("ACK")
        assert duplicate_ack.get("status") == "duplicate", f"Expected duplicate ACK, got {duplicate_ack}"
        assert duplicate_ack.get("seq") == 1
        assert duplicate_ack.get("questionId") == q1["questionId"]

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
        print(f"[CLIENT-1] question={q1['questionId']} player=SimPlayer-1 seq=1 ACK={ack1.get('status')} duplicateACK={duplicate_ack.get('status')} RESULT={result1.get('correct')} score={result1.get('score')}")
        print(f"[CLIENT-2] question={q2['questionId']} player=SimPlayer-2 seq=1 ACK={ack2.get('status')} RESULT={result2.get('correct')} score={result2.get('score')}")
        print("[TEST] WELCOME session IDs received but deliberately not printed")
        u1.close(); u2.close()
    finally:
        c1.sock.close(); c2.sock.close()


if __name__ == "__main__":
    main()
