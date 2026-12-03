@ECHO OFF
SETLOCAL
REM Codex SessionStart hook on Windows: runs gsd-check-update.js beside this file on the repository's Node.
REM Node, in order: GSD_NODE_PATH when it is set and names a file (not a folder), the shared Node printed by
REM node-path.ps1, the first node.exe on PATH. Without one it prints a hint on stderr and exits 0. Every path is
REM relative to this file.
SET "GSD_NODE="
IF DEFINED GSD_NODE_PATH IF EXIST "%GSD_NODE_PATH%" IF NOT EXIST "%GSD_NODE_PATH%\*" SET "GSD_NODE=%GSD_NODE_PATH%"
IF NOT DEFINED GSD_NODE FOR /F "usebackq delims=" %%N IN (`powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\src\godot-game\tools\node-setup\node-path.ps1" ^<NUL 2^>NUL`) DO IF NOT DEFINED GSD_NODE SET "GSD_NODE=%%N"
IF NOT DEFINED GSD_NODE FOR /F "delims=" %%N IN ('where $PATH:node.exe 2^>NUL') DO IF NOT DEFINED GSD_NODE SET "GSD_NODE=%%N"
IF NOT DEFINED GSD_NODE (
  1>&2 ECHO gsd-check-update.cmd: no Node; install the shared Node: powershell -NoProfile -ExecutionPolicy Bypass -File src\godot-game\tools\node-setup\setup.ps1, see docs/workflow/setup.md
  EXIT /B 0
)
"%GSD_NODE%" "%~dp0gsd-check-update.js" %*
EXIT /B %ERRORLEVEL%
