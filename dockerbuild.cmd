@echo off
setlocal

if "%DOCKER_REGISTRY%"=="" (
    echo Error: DOCKER_REGISTRY is not set.
    exit /b 1
)

set "IMAGE=envoyreader2"
set "TAG=latest"

docker build --platform linux/amd64 -t %IMAGE%:%TAG% .
if %ERRORLEVEL% NEQ 0 exit /b %ERRORLEVEL%

docker tag %IMAGE%:%TAG% %DOCKER_REGISTRY%/%IMAGE%:%TAG%
if %ERRORLEVEL% NEQ 0 exit /b %ERRORLEVEL%

docker push %DOCKER_REGISTRY%/%IMAGE%:%TAG%
if %ERRORLEVEL% NEQ 0 exit /b %ERRORLEVEL%