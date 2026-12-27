<!-- coderabbit-ai-generated:v1 -->

# Windows administration app

The Windows app manages Supabase products and orders and edits the website source files on your computer. Product changes affect the store immediately; order status is for the store's own workflow. The current storefront does not show that status to customers. Website file edits must be deployed through your normal hosting process. Images can be managed using the Open folder button; product images use URLs.

## Set up access once

1. Run `supabase/migrations/20261227000000_store.sql` if the store tables have not yet been created. Then run `supabase/migrations/20261227000001_store_admin.sql` in the same Supabase project's SQL editor.
2. Create a user in Supabase Authentication and confirm the user's email. Sign-in uses that user's email and password.
3. In the SQL editor, replace the email below with the user's exact email and run this as the project owner. Confirm that one row was inserted. Repeat for each administrator.

   ```sql
   insert into public.store_admins (user_id)
   select id from auth.users where email = 'admin@example.com'
   on conflict (user_id) do nothing;
   ```

   To revoke access, delete the corresponding row from `public.store_admins`. Administrators can see customer and delivery details and manage products and order status. Ordinary authenticated users cannot do so.
4. Start the app, enter the project URL and **public anon key** from `supabase-config.js`, then sign in. Do not use the service-role or secret key. Credentials are kept in memory only and must be entered again on restart. Internet access is required for database administration.

## Build on Windows

Install the .NET 10 SDK on Windows x64. Open PowerShell in the repository root and run this single command:

```powershell
dotnet publish .\windows-admin\NutrinSports.Admin.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\windows-admin\publish
```

Run `windows-admin\publish\NutrinSports.Admin.exe`. The executable includes the .NET runtime; the app still requires an internet connection for Supabase. Building downloads .NET dependencies from NuGet on the first build. For other Windows architectures, change the runtime identifier and use a suitable SDK.

## Use

- **Products:** create, edit, hide, or delete products. Products referenced by orders cannot be deleted; hide them instead. Enter prices using a period for decimals. Image URLs must be accessible to storefront visitors.
- **Orders:** refresh the list, select an order to view its items and customer details, and update its status. Payment and delivery are arranged separately.
- **Website files:** choose the local repository folder, select a file, edit and save. Open folder gives access to assets and other files. Review changes and deploy the website through your hosting provider for them to appear online.
