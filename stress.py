import subprocess, sys, threading, time
bad = total = 0; end = time.time() + 60 * int(sys.argv[1]); lock = threading.Lock()
def worker():
    global bad, total
    while time.time() < end:
        r = subprocess.run([sys.executable, "tests/test_bridge_roundtrip.py"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        with lock:
            total += 1
            if r.returncode: bad += 1; print(r.stdout[-900:]); sys.stdout.flush()
ts = [threading.Thread(target=worker) for _ in range(4)]
[t.start() for t in ts]; [t.join() for t in ts]
print("SUITE %d failed of %d" % (bad, total))
