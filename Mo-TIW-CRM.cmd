@echo off
rem Nhay dup file nay de chay TIW CRM (dich vu du doan + ung dung web), trinh duyet tu mo http://localhost:5080
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\chay-local.ps1" %*
if errorlevel 1 pause
