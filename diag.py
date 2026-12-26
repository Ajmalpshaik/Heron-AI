"""Throwaway: where does ConnectionResetError come from? Never merged."""
import importlib.util, os, socket, subprocess, sys, threading, time, traceback, collections, platform
print(platform.release())

def kernel(rounds=400):
    """Plain AF_UNIX: the reader closes with bytes unread, after answering."""
    seen = collections.Counter()
    path = "/tmp/diag-kernel.sock"
    if os.path.exists(path): os.remove(path)
    ls = socket.socket(socket.AF_UNIX); ls.bind(path); ls.listen(16)
    def serve():
        for _ in range(rounds):
            c, _a = ls.accept(); got = 0
            while got <= 1024 * 1024:
                got += len(c.recv(min(4096, 1024 * 1024 + 1 - got)))
            c.sendall(b'{"error": "request_too_long"}\n'); c.close()
    t = threading.Thread(target=serve); t.daemon = True; t.start()
    for _ in range(rounds):
        s = socket.socket(socket.AF_UNIX); s.connect(path); h = s.makefile("rwb", buffering=0)
        step = "write"
        try:
            n = h.write(b"x" * (1024 * 1024 + 88)); step = "read(sent %s)" % n
            line = b""
            while not line.endswith(b"\n"):
                b = h.read(1)
                if not b: break
                line += b
            step = "read past"
            seen["answer %d bytes" % len(line)] += 1
        except OSError as e:
            seen["%s: %s" % (step, e)] += 1
        h.close(); s.close()
    print("KERNEL", dict(seen))

spec = importlib.util.spec_from_file_location("rt", "tests/test_bridge_roundtrip.py")
rt = importlib.util.module_from_spec(spec); spec.loader.exec_module(rt)

def flood(rounds=150):
    seen = collections.Counter()
    proc, pipe, token = rt._started(rt.REVIT_VERSION, "600")
    rt.TOKEN = token
    threading.Thread(target=lambda: [None for _ in proc.stdout], daemon=True).start()
    for _ in range(rounds):
        step = "flood connect"
        try:
            f = rt.connect(pipe); step = "flood write"
            n = f.write(b'{"op": "ping", "junk": "' + b"x" * (1024 * 1024 + 64)); step = "flood read (sent %s)" % n
            line = b""
            while not line.endswith(b"\n"):
                b = f.read(1)
                if not b: break
                line += b
            seen["flood answer %d" % len(line)] += 1
        except Exception as e:
            seen["%s: %r" % (step, e)] += 1
        f.close()
        try:
            step = "ping"
            h = rt.connect(pipe); rt.call(h, "ping"); seen["ping ok"] += 1; h.close()
        except Exception as e:
            seen["%s: %r" % (step, e)] += 1
    proc.terminate()
    print("FLOOD", dict(seen)); sys.stdout.flush()

if sys.argv[1] == "one":
    # the suite itself, with where it broke said
    src = open("tests/test_bridge_roundtrip.py").read().replace(
        'except Exception as exc:\n        failures.append("%s: %s" % (type(exc).__name__, exc))',
        'except Exception as exc:\n        import traceback; traceback.print_exc()\n        failures.append("%s: %s" % (type(exc).__name__, exc))')
    assert "import traceback; traceback" in src
    p = "tests/_diag_suite.py"
    if not os.path.exists(p): open(p, "w").write(src)
    sys.exit(0)

kernel()
hog = [subprocess.Popen([sys.executable, "-c", "while True: pass"]) for _ in range(int(sys.argv[2]))]
flood()
bad = 0; total = 0; end = time.time() + 60 * int(sys.argv[3]); lock = threading.Lock()
def worker():
    global bad, total
    while time.time() < end:
        t = time.time()
        r = subprocess.run([sys.executable, "tests/_diag_suite.py"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        with lock:
            total += 1
            if r.returncode:
                bad += 1
                print("---- FAILED after %.1fs" % (time.time() - t)); print(r.stdout[-3500:]); sys.stdout.flush()
ts = [threading.Thread(target=worker) for _ in range(4)]
[t.start() for t in ts]; [t.join() for t in ts]
for h in hog: h.kill()
print("SUITE %d failed of %d" % (bad, total))
