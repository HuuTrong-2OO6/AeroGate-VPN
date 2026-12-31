Set fso = CreateObject("Scripting.FileSystemObject")
Set shell = CreateObject("WScript.Shell")
dir = fso.GetParentFolderName(WScript.ScriptFullName)

nodeExe = "node"
If fso.FileExists("C:\App\nodde.js\node.exe") Then
    nodeExe = """C:\App\nodde.js\node.exe"""
ElseIf fso.FileExists("C:\Program Files\nodejs\node.exe") Then
    nodeExe = """C:\Program Files\nodejs\node.exe"""
End If

shell.CurrentDirectory = dir
shell.Run nodeExe & " """ & dir & "\server.mjs""", 0, False
