' Запускає рекордер зі значком у треї (без вікна на екрані).
' У треї (стрілочка догори біля годинника) з'явиться іконка "запис іде".
Dim sh, fso, dir
Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
dir = fso.GetParentFolderName(WScript.ScriptFullName)
sh.Run "powershell -NoProfile -ExecutionPolicy Bypass -File """ & dir & "\recorder_tray.ps1""", 0, False
