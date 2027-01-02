<!-- coderabbit-ai-generated:v1 -->

# WinUI 3 migration (in progress)

This project is an unfinished WinUI 3 replacement for the Windows Forms admin app. It is not the release build and must not be distributed yet. The existing `../build.ps1` continues to build Windows Forms.

The code uses the shared core services for sign-in, MFA, recovery and store operations. Windows build and execution, visual matching, and end-to-end Supabase workflows still require verification. Feature parity remains incomplete, including the previous idle-logout behavior during open dialogs. Finish and verify the replacement before changing the existing build.
