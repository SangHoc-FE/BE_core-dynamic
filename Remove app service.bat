@ECHO OFF
echo Remove Win Service...
echo ---------------------------------------------------
sc stop "[MKAC] Core service"
echo ---------------------------------------------------
sc delete "[MKAC] Core service"
pause
echo Done.