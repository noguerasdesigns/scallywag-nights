#!/bin/bash
# Double-click on macOS (or run ./play.command on Linux) to play Scallywag Nights locally.
cd "$(dirname "$0")"
PORT=8000
URL="http://localhost:$PORT/"
(sleep 1; (open "$URL" 2>/dev/null || xdg-open "$URL" 2>/dev/null || echo "Open $URL in your browser")) &
echo "Scallywag Nights is running at $URL  (close this window to stop)"
python3 -m http.server $PORT 2>/dev/null || python -m http.server $PORT
