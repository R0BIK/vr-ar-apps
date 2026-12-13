import json
import os
import random
import time
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

HOST = "127.0.0.1"
PORT = 8080
BASE_DIR = os.path.dirname(os.path.abspath(__file__))
REPORTS_FILE = os.path.join(BASE_DIR, "reports_log.json")


def load_reports():
    if not os.path.exists(REPORTS_FILE):
        return []
    try:
        with open(REPORTS_FILE, "r", encoding="utf-8") as f:
            data = json.load(f)
            return data if isinstance(data, list) else []
    except Exception:
        return []


def save_reports(reports):
    with open(REPORTS_FILE, "w", encoding="utf-8") as f:
        json.dump(reports, f, ensure_ascii=False, indent=2)


def generate_telemetry():
    co2 = random.randint(410, 890)
    voltage = round(random.uniform(216.5, 225.5), 1)
    temperature = round(random.uniform(21.2, 29.8), 1)
    load_percent = random.randint(38, 92)
    status = "WARNING" if (co2 > 800 or load_percent > 85) else "NORMAL"
    return {
        "stationName": "Цех №2 — Стенд діагностики",
        "co2Ppm": co2,
        "voltageV": voltage,
        "temperatureC": temperature,
        "loadPercent": load_percent,
        "status": status,
        "timestamp": datetime.now().strftime("%H:%M:%S"),
    }


class WorkshopHandler(BaseHTTPRequestHandler):
    def _send_json(self, status_code, payload):
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.end_headers()
        self.wfile.write(body)

    def do_OPTIONS(self):
        self.send_response(204)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type")
        self.end_headers()

    def do_GET(self):
        if self.path == "/api/workshop/telemetry":
            time.sleep(0.35)
            payload = generate_telemetry()
            print(f"[GET] /api/workshop/telemetry -> CO2={payload['co2Ppm']}ppm, V={payload['voltageV']}V, Status={payload['status']}")
            self._send_json(200, payload)
            return

        if self.path == "/api/workshop/reports":
            reports = load_reports()
            self._send_json(200, {"count": len(reports), "reports": reports})
            return

        self._send_json(404, {"error": "Endpoint not found"})

    def do_POST(self):
        if self.path != "/api/workshop/reports":
            self._send_json(404, {"error": "Endpoint not found"})
            return

        time.sleep(0.35)
        content_length = int(self.headers.get("Content-Length", 0))
        raw_body = self.rfile.read(content_length)

        try:
            data = json.loads(raw_body.decode("utf-8"))
        except Exception as exc:
            self._send_json(400, {"error": f"Invalid JSON: {exc}"})
            return

        reports = load_reports()
        report_id = f"RPT-{len(reports) + 1:04d}"
        safety_ok = bool(data.get("safetyEnabled", False))
        errors = int(data.get("errorCount", 0))
        verdict = "ACCEPTED" if (safety_ok and errors == 0) else "REVIEW_REQUIRED"

        record = {
            "reportId": report_id,
            "receivedAtUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
            "verdict": verdict,
            "payload": data,
        }
        reports.append(record)
        save_reports(reports)

        print(f"[POST] /api/workshop/reports -> {report_id} ({verdict})")
        print(json.dumps(data, ensure_ascii=False, indent=2))

        self._send_json(
            201,
            {
                "reportId": report_id,
                "verdict": verdict,
                "message": "Звіт телеметрії успішно збережено",
            },
        )

    def log_message(self, format, *args):
        return


def main():
    server = ThreadingHTTPServer((HOST, PORT), WorkshopHandler)
    print(f"Workshop Telemetry REST API running at http://{HOST}:{PORT}")
    print(f"  GET  http://{HOST}:{PORT}/api/workshop/telemetry")
    print(f"  POST http://{HOST}:{PORT}/api/workshop/reports")
    print(f"  GET  http://{HOST}:{PORT}/api/workshop/reports")
    print("Press Ctrl+C to stop.")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nServer stopped.")
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
