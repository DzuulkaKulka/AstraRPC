"""Integration test using a disposable HOME and a local Discord IPC stand-in."""
import json
import os
from pathlib import Path
import socket
import struct
import subprocess
import sys
import time

def receive(stream):
    op, size = struct.unpack("<II", stream.read(8))
    return op, json.loads(stream.read(size))

def send(stream, data):
    raw = json.dumps(data).encode()
    stream.write(struct.pack("<II", 1, len(raw)) + raw)
    stream.flush()

fake_codex, app = sys.argv[1:]
with socket.socket(socket.AF_UNIX) as server:
    server.settimeout(20)
    runtime = os.environ.get("XDG_RUNTIME_DIR") or os.environ["TMPDIR"]
    server.bind(os.path.join(runtime, "discord-ipc-0"))
    server.listen()
    process = subprocess.Popen([fake_codex, "60"])
    try:
        log = Path(os.environ["CODEX_HOME"]) / "sessions" / "test.jsonl"
        events = [
            {"payload": {"source": "cli", "cwd": "/home/demo/PrivateProject"}},
            {"type": "turn_context", "payload": {"model": "gpt-6.3-astra"}},
            {"type": "event_msg", "payload": {"type": "token_count", "rate_limits": {
                "primary": {"used_percent": 42, "window_minutes": 300, "resets_at": int(time.time())+600}}}},
        ]
        log.write_text("".join(json.dumps(row)+"\n" for row in events))
        subprocess.run([app, "--check"], check=True, timeout=10)
        service = subprocess.Popen([app, "--run"])
        try:
            conn, _ = server.accept()
            conn.settimeout(10)
            with conn, conn.makefile("rwb") as stream:
                op, hello = receive(stream)
                assert op == 0 and hello["client_id"] == "1517375602662051900"
                send(stream, {"evt": "READY"})
                op, msg = receive(stream)
                assert op == 1 and msg["cmd"] == "SET_ACTIVITY"
                activity = msg["args"]["activity"]
                assert activity["details"] == "GPT 6.3 Astra" and "42%" in activity["state"]
                assert "PrivateProject" not in str(msg)
                send(stream, {"nonce": msg["nonce"]})
                status = Path(os.environ["XDG_DATA_HOME"]) / "AstraRPC" / "status.txt"
                if sys.platform == "darwin":
                    status = Path.home() / "Library/Application Support/AstraRPC/status.txt"
                for _ in range(50):
                    if status.exists() and "1/1" in status.read_text():
                        break
                    time.sleep(.1)
                else:
                    raise RuntimeError("Missing acknowledgment")
        finally:
            service.terminate()
            service.wait(timeout=5)
    finally:
        process.terminate()
        process.wait(timeout=5)
