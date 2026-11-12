@echo off
rem Double-click on Windows to play Scallywag Nights locally.
cd /d "%~dp0"
start "" http://localhost:8000/
echo Scallywag Nights is running at http://localhost:8000/  (close this window to stop)
py -m http.server 8000 2>nul || python -m http.server 8000
