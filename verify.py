import json
import subprocess
import tempfile
from pathlib import Path

dll = Path(__file__).resolve().parent / "bin/Release/net10.0/ReleaseLog.dll"

with tempfile.TemporaryDirectory() as folder:
    db = Path(folder) / "demo.db"

    def run(*args, expected=0, database=db):
        result = subprocess.run(
            ["dotnet", str(dll), str(database), *args],
            capture_output=True,
            encoding="utf-8",
            timeout=20,
        )
        assert result.returncode == expected, result
        return result.stdout

    assert json.loads(run("list", "billing")) == []
    first = int(run("add", "Billing", "1.2.0", "failed"))
    second = int(run("add", "billing", "1.2.0", "succeeded"))
    run("add", "search", "2.0.0", "succeeded")
    run("add", "billing", "1.2.1", "unknown", expected=2)
    run("add", "bad'input", "1.2.1", "failed", expected=2)
    run("list", "billing", database=Path(folder) / "missing" / "other.db", expected=1)
    history = json.loads(run("list", "BILLING"))
    assert [entry["Id"] for entry in history] == [second, first]
    assert [entry["Status"] for entry in history] == ["succeeded", "failed"]
    assert all(entry["Version"] == "1.2.0" for entry in history)

print("Passed: empty history, cross-process persistence, retries, ordering, service isolation, validation and database error handling.")
