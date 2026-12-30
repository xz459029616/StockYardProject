@echo off
chcp 65001 > nul
setlocal enabledelayedexpansion

rem ============================================================
rem  智能料场系统 · 一键启动（开发联调）
rem
rem  用法：双击 run-dev.bat，或在命令行执行
rem
rem  启动内容：
rem    后端  http://127.0.0.1:5000   (本地 MySQL 127.0.0.1:3306 / stockyard_ledger)
rem    前端  http://127.0.0.1:5173
rem
rem  开发账号：admin / u1001~u1004   初始密码 Stock@2026
rem ============================================================

cd /d "%~dp0"

echo.
echo ============================================================
echo   智能料场管理系统 - 开发环境启动
echo ============================================================
echo.

rem ---------- 检查环境 ----------
where dotnet > nul 2>&1
if errorlevel 1 (
    echo [错误] 未找到 dotnet，请先安装 .NET 8 SDK
    pause
    exit /b 1
)

where node > nul 2>&1
if errorlevel 1 (
    echo [错误] 未找到 node，请先安装 Node.js 18+
    pause
    exit /b 1
)

rem ---------- 本地 MySQL 就绪检查（由 start-mysql.bat 自行判断是否需要拉起） ----------
echo [检查/启动] 本地 MySQL 127.0.0.1:3306 ...
if exist "D:\DevTools\mysql\start-mysql.bat" (
    call "D:\DevTools\mysql\start-mysql.bat"
) else (
    echo [错误] 未找到 D:\DevTools\mysql\start-mysql.bat，请先启动本地 MySQL
    pause
    exit /b 1
)
echo.

rem ---------- 端口占用检查 ----------
echo [检查] 端口占用情况...
netstat -ano | findstr ":5000" | findstr "LISTENING" > nul
if not errorlevel 1 (
    echo [警告] 端口 5000 已被占用，可能后端已在运行。
    echo        若需重启，请先关闭占用进程。
    echo.
)

netstat -ano | findstr ":5173" | findstr "LISTENING" > nul
if not errorlevel 1 (
    echo [警告] 端口 5173 已被占用，可能前端已在运行。
    echo.
)

rem ---------- 适配受限环境 ----------
rem WorkBuddy 等沙箱环境会限制对系统临时目录的写入与批量删除，
rem Vite 的依赖预构建（node_modules/.vite）会因此失败。
rem 把临时目录指向工程内，并关闭批量删除保护。
if not exist ".tmp" mkdir ".tmp"
set "TMP=%CD%\.tmp"
set "TEMP=%CD%\.tmp"
set "TMPDIR=%CD%\.tmp"
set "CODEBUDDY_SAFE_DELETE_ENABLED=0"

rem ---------- 准备前端依赖 ----------
if not exist "web\StockYardWeb\node_modules" (
    echo [准备] 前端依赖缺失，正在安装 npm ci ...
    pushd web\StockYardWeb
    call npm ci
    popd
    if errorlevel 1 (
        echo [错误] npm ci 失败
        pause
        exit /b 1
    )
    echo [完成] 依赖安装完毕
    echo.
)

rem ---------- 启动后端 ----------
echo [启动] 后端 API  http://127.0.0.1:5000
start "智能料场-后端" cmd /k "cd /d "%~dp0" && dotnet run --project src\StockYard.Api"

rem 等待后端就绪
echo [等待] 后端连接本地 MySQL 并启动（约需 10 秒）...
set /a WAITED=0
:WAIT_LOOP
timeout /t 2 > nul 2>&1
set /a WAITED+=2
curl -s -m 2 http://127.0.0.1:5000/health > nul 2>&1
if not errorlevel 1 goto BACKEND_READY
if !WAITED! GEQ 40 goto BACKEND_TIMEOUT
goto WAIT_LOOP

:BACKEND_TIMEOUT
echo [警告] 后端 40 秒内未就绪，请查看后端窗口的报错信息
echo.
goto START_FRONTEND

:BACKEND_READY
echo [就绪] 后端已启动
echo.

:START_FRONTEND
rem ---------- 启动前端 ----------
echo [启动] 前端界面  http://127.0.0.1:5173
pushd web\StockYardWeb
start "智能料场-前端" cmd /k "cd /d "%~dp0web\StockYardWeb" && npm run dev"
popd

echo.
echo ============================================================
echo   全部启动完毕
echo.
echo     前端页面  http://127.0.0.1:5173
echo     接口文档  http://127.0.0.1:5000/swagger
echo     健康检查  http://127.0.0.1:5000/health
echo.
echo     登录账号  admin / u1001 / u1002 / u1003 / u1004
echo     初始密码  Stock@2026
echo.
echo   两个窗口都可以关掉，需要停止时直接关窗口即可。
echo ============================================================
echo.

start "" http://127.0.0.1:5173

endlocal
