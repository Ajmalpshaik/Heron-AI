import importlib.util, sys, time
sys.path.insert(0, "tests")
spec = importlib.util.spec_from_file_location("rt", "tests/test_bridge_roundtrip.py")
rt = importlib.util.module_from_spec(spec); spec.loader.exec_module(rt)
for i in range(int(sys.argv[1])):
    f = []; t = time.time(); rt.a_long_job_never_holds_the_door(f); print(f, "%.1fs" % (time.time() - t)); sys.stdout.flush()
