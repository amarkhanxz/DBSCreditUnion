@echo off
REM ======================================================================
REM  DBS Credit Union - creates the database by running scripts 01 - 04.
REM  Usage:  SetupDatabase.bat [ServerName] [sample]
REM     e.g. SetupDatabase.bat .\SQLEXPRESS sample
REM  Default server is .\SQLEXPRESS (Windows authentication).
REM  Pass "sample" as the 2nd argument to also load demo accounts (script 05).
REM ======================================================================
setlocal
set SERVER=%~1
if "%SERVER%"=="" set SERVER=.\SQLEXPRESS
cd /d "%~dp0"

for %%F in (01_CreateDatabase.sql 02_CreateTables.sql 03_StoredProcedures.sql 04_SeedUsers.sql) do (
    echo Running %%F on %SERVER% ...
    sqlcmd -S "%SERVER%" -E -C -I -b -i "%%F" || goto :error
)

if /I "%~2"=="sample" (
    echo Running 05_SampleAccounts.sql ...
    sqlcmd -S "%SERVER%" -E -C -I -b -i "05_SampleAccounts.sql" || goto :error
)

echo.
echo Database setup complete.  Log in with admin / Admin@123
goto :eof

:error
echo.
echo *** Database setup FAILED - see the message above. ***
exit /b 1
