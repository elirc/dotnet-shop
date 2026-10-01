"""Run the complete .NET suite against a helper-owned temporary PostgreSQL cluster."""
import argparse
import os
from pathlib import Path
import shutil
import socket
import subprocess
import tempfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--postgres-bin", default=os.environ.get("PG_BIN", "C:/Program Files/PostgreSQL/18/bin"))
parser.add_argument("--dotnet", default="dotnet")
parser.add_argument("--results", default="TestResults/local")
args = parser.parse_args()
root = Path(__file__).resolve().parent.parent
binary = Path(args.postgres_bin)
suffix = ".exe" if os.name == "nt" else ""
initdb = binary / ("initdb" + suffix)
pgctl = binary / ("pg_ctl" + suffix)
if not initdb.is_file() or not pgctl.is_file():
    parser.error("Supply --postgres-bin pointing to installed PostgreSQL binaries.")
results = (root / args.results).resolve()
results.mkdir(parents=True, exist_ok=True)
scratch = Path(tempfile.mkdtemp(prefix="netshop-test-" )).resolve()
assert scratch.parent == Path(tempfile.gettempdir()).resolve() and scratch.name.startswith("netshop-test-")
data = scratch / "data"
flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
started = False

def run_visible(command, **kwargs):
    print("Running: " + " ".join(map(str, command)), flush=True)
    must_succeed = kwargs.pop("check", False)
    # A server child can inherit a pipe and keep communicate() waiting after pg_ctl exits.
    with tempfile.TemporaryFile() as output:
        completed = subprocess.run(command, stdout=output, stderr=subprocess.STDOUT, **kwargs)
        output.seek(0)
        print(output.read().decode("utf-8", errors="replace"), flush=True)
    if must_succeed: completed.check_returncode()
    return completed

try:
    run_visible([str(initdb), "-D", str(data), "-U", "astra_test", "-A", "trust", "--no-locale", "--no-sync", "-E", "UTF8"], check=True, creationflags=flags)
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        port = probe.getsockname()[1]
    run_visible([str(pgctl), "-D", str(data), "-l", str(results / "postgres.log"), "-o", f"-p {port} -h 127.0.0.1", "-w", "start"], check=True, creationflags=flags)
    started = True
    env = os.environ.copy()
    env["NETSHOP_TEST_SERVER"] = f"Host=127.0.0.1;Port={port};Database=postgres;Username=astra_test;Pooling=false"
    command = [args.dotnet, "test", "NetShopifyLite.sln", "--no-restore", "-m:1", "-nodeReuse:false", "-p:UseSharedCompilation=false", "--logger", "trx", "--results-directory", str(results)]
    outcome = run_visible(command, cwd=root, env=env, creationflags=flags)
finally:
    if started:
        run_visible([str(pgctl), "-D", str(data), "-m", "fast", "-w", "stop"], check=True, creationflags=flags)
        print("Owned PostgreSQL cluster stopped.", flush=True)
    # Only remove the exact directory allocated by this helper, after server shutdown.
    assert scratch.parent == Path(tempfile.gettempdir()).resolve() and scratch.name.startswith("netshop-test-")
    shutil.rmtree(scratch)
raise SystemExit(outcome.returncode)
