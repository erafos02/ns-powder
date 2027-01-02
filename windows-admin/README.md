<!-- coderabbit-ai-generated:v1 -->

# Windows administration app

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:3363dd829ddc66c745d08596c830c168516e5fbe95716eac8d1f150a124792b2 -->

The Windows app manages Supabase products and orders and edits the website source files on your computer. Product changes affect the store immediately. Once order tracking is configured, customers can see their order status using their reference and checkout phone number. Website file edits must be deployed through your normal hosting process. Images can be managed using the Open folder button; product images use URLs.

<!-- /coderabbit-ai-generated:v1 -->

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
<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:4e2887824e4b4ca8859f4aefc16d49d6d81ad1b8bf5930afe65937ebbd009194 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:9ae305e8250aa872828c169e8cff195f2840d7449e4f7055e595864a276043d3 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:b4bcd322af07f294931ff0b423c25782169e37fdcaeaf251a9934b150f42ddb9 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:f3a3f0e57bb2be47574d6bfb2a754402bb2fdafcf6fd3eac419119f6a6f4deec -->

4. Start the app and enter the project URL, **public anon key**, administrator email and password. The URL and anon key are always masked. The password can be shown only when no sign-in is saved. Select **Encrypt and save sign-in on this Windows account**, then sign in. A loading indicator runs while sign-in is in progress. After successful admin sign-in, Windows Data Protection saves the credentials, including the email, for the current Windows user. Click the empty Supabase URL field next time to restore the saved sign-in. The app shows a partially masked email and keeps the saved password hidden. To enter a different account or replace outdated credentials, choose **Forget saved sign-in**. Anyone using the same Windows account can use the saved credentials to attempt sign-in.

After signing in, **Overview** shows product, category and order counts, including active products and new orders. Select **Refresh overview** to load the current totals.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:6bd621950e6aec7a80374918222926f5a1920a8e0c38a46b2be24a357ebb73a5 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:4ca4e908ef0c8206eb68ba58a57f9e3f99d94173903d888d83a6952964b00d4b -->

## UI migration status

The current admin UI uses Windows Forms. Shared C# services for authentication, catalog, and other admin operations are in the `core` project and remain used by the existing app. The WinUI 3 UI and its Windows build have not yet been completed. Validate the replacement on Windows, including sign-in, MFA, recovery, and admin workflows, before distributing it.

## Build on Windows

<!-- /coderabbit-ai-generated:v1 -->

Download the repository version containing the `windows-admin` folder, extract it, and open PowerShell in that repository folder. Run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\windows-admin\build.ps1
```

The script finds an installed .NET 10 SDK or downloads Microsoft's signed installer and installs the SDK for the current Windows user under `%LOCALAPPDATA%\NutrinSports\dotnet`. It does not change the system PATH. The first build requires internet access to Microsoft and NuGet. The execution policy bypass applies only to the build process.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:d7f55f17e751dec0d3fe73f00dd5f568e863fd4d948995576db2ef811ad17426 -->

Run `windows-admin\publish\NutrinSports.Admin.exe` when the build finishes. The executable includes the .NET runtime; the app still requires an internet connection for Supabase. This command builds for Windows x64. The app opens in full screen on its current monitor. Press **F11** or select the restore button to return to a normal window; the top bar also contains minimize and close buttons.

<!-- /coderabbit-ai-generated:v1 -->

If you see `dotnet is not recognized` when running `dotnet publish` directly, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and reopen PowerShell, or use the build command above. If PowerShell cannot find `build.ps1`, download the version of the repository containing the `windows-admin` folder and run the command from that extracted folder.

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:409583fb14a83d870712dba1ce48971130d77e69947737d92f95bc4f0e0d9ac2 -->

## Two-factor authentication

Before using this version, apply `supabase/migrations/20261227000008_admin_mfa.sql` after the earlier migrations. This requires an AAL2 session for store administrators who have a verified factor; older admin clients cannot manage store data after enrollment. Enable TOTP enrollment and verification in Supabase Auth settings. Deploy the recovery function with `supabase functions deploy admin-mfa-recovery --no-verify-jwt`; it verifies the administrator password and email OTP itself before using its server-only service key. Configure Supabase email delivery and the Magic Link email template to include `{{ .Token }}` so the user can enter the code in the app. Never put the service-role key in the app.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:2d4034cee8572c315239ea529d2382715d2804e68c183c463476776d34c1ca8c -->

After signing in, use **Settings → Enable Google Authenticator**. Scan the QR code or select **Show setup key** and enter the key in the authenticator app. You can use **Save setup key** to save it to a text file: the file is unencrypted, and anyone who obtains the key can generate your codes. Store it securely. Verify the six-digit code to finish; the saved key is not active if setup is cancelled. Future sign-ins require a fresh code. Until setup is complete, the app warns that the account has no authenticator.

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:b460aeacbf80fd5d4df7db88ca7812d8383c093e70c9b1d46d157df94b779a31 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:18c6a26d0e3bc03e8e507fbfe58efbdd9d2877968d1664627bd59d7940805d1d -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:256d48a97f9b5dcdbd0e12a8e3b2ff251cb5fd9a023d2bdbe702853f6a4caeb5 -->

If the authenticator is lost, enter the URL, public anon key, administrator email and password, select encrypted local sign-in, and choose **Lost authenticator? Recover by email**. Eight code boxes appear initially. Enter or paste the email code; six- through ten-digit codes are supported, and extra boxes appear when needed. Use **Resend email** to request another code or **Back to admin sign-in** to cancel. A valid email code removes that account's TOTP factors and revokes existing sessions. Previously issued access tokens can remain valid until they expire. Sign in again and enroll a new authenticator. Recovery is limited to five requests per 15 minutes per account. Email recovery means access to both the password and email can disable the second factor.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

## Use

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:6d4a19a75b1cccdb383a9287370482882d1dfb1ae8729b93464da4ec0e49f0f8 -->

- **Products:** apply `supabase/migrations/20261227000010_product_images_and_numbers.sql` once after earlier migrations, then rebuild the admin app. Create, edit, hide, or delete products. Products referenced by orders cannot be deleted; hide them instead. Product Number is optional, accepts up to 80 characters, and is visible only to store administrators. Enter prices using a period for decimals. Choose an image to upload a JPG, PNG, or WebP file of up to 10 MB and 16 megapixels. A square 1200 × 1200 px image is recommended; the website fits the image without cropping. Existing image URLs remain unchanged unless the image is replaced or removed. Uploaded images are public and remain in Storage after replacement or deletion; remove unused files in the Supabase dashboard only after checking they are not in use.

<!-- /coderabbit-ai-generated:v1 -->
<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:0a515b0b88b344998718f9c38a5ae9230f2689a699f99e818d01f3ecac4e63eb -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:0d82cf6c49dd802b228d7474d9cd9be0cbe95d1d898ffe649da7973e031740e7 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:a6cec489c4544c870b4e68aa5855b4680c4b4265a137e2a178f57585ec27fa33 -->

- **Slides:** run `supabase/migrations/20261227000002_slides.sql` after the store and admin migrations, then run `supabase/migrations/20261227000005_slideshow_settings.sql` before deploying the updated website and admin app. In the Slides tab, create or select a slide, enter an image description, optionally enter a full HTTP(S) link, choose a JPG, PNG or WebP image (maximum 10 MB), set its display order and visibility, and save. Lower order numbers appear first. Edit, hide or delete slides in the same tab. Use the playback settings to enable or stop automatic advance and set the interval from 2 to 120 seconds. Only store administrators can change these settings. Changes apply when visitors reload the page. Visitors can stop automatic playback for their current visit by choosing a slide or using the arrow controls; reduced-motion settings stop it initially. The carousel stays hidden when no slides are visible; if settings are unavailable, slides remain available for manual browsing.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->
- Uploaded images are stored in the public `slides` Storage bucket, so their URLs are public even if a slide is hidden. Replacing or deleting a slide does not remove its image from Storage; remove unused images in the Supabase dashboard after checking they are not in use.
<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:7e050c93b27549b64258b39688e84e20193f34956f07a3ed585a24731bbb634e -->

- **Categories and order references:** after the first three migrations, run `supabase/migrations/20261227000003_categories_order_references.sql` in the same project before deploying the updated website and admin app. In **Categories**, add, edit, hide, reorder, delete, and upload images for categories. Assign a category to each product in **Products**. Deleting a category makes its products uncategorized. Uploaded images are public and remain in Storage when replaced or deleted; remove unused files in the Supabase dashboard after checking they are not in use.
- **Orders:** customers receive a unique 11-digit reference, with a copy button on the confirmation page. Search for it in **Orders**, select an order to view its items and customer details, and update its status. Existing orders receive numeric references during migration; their original UUIDs still work in admin search. Payment and delivery are arranged separately.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->
<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:cd516d98adf7559f77e774b106ebd5effbb1fa7289df9673b7f395ea31a7e53c -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:7d43e329ed65f03c57a032e796b14d415d78554d3224dd893a49f8b2bff15f11 -->

- **Page content:** apply `supabase/migrations/20261227000006_page_content.sql` once after the store and admin migrations, then deploy the updated website and rebuild the admin app. In **Page content**, choose About or Contact and add, edit, reorder, or delete text. Use intro or section for headings and paragraphs, and FAQ for expandable questions. On Contact, place a section immediately before FAQ entries to display its heading and text beside them; use display order to arrange both the heading and questions. Content is public plain text; changes appear when visitors reload the page. The homepage story teaser is separate from the About page.

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:0238f39fce254edc6c09b2bf6c92e8173123b41b1c3bbfcfd07d1793180df7b7 -->

- **Contact methods:** run `supabase/migrations/20261227000007_contact_methods.sql` once after the store admin migration, then deploy the website and rebuild the admin app. In **Contact methods**, add, edit, hide, reorder, or delete cards. Set the icon, heading, description, contact detail, optional badge and note, button text, and an HTTPS or `mailto:` link. For WhatsApp use `https://wa.me/` followed by the full number; for email use `mailto:` followed by the address. Add real contact information before making cards visible. The intro and FAQ text remains editable under **Page content**.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:444019ec9cd94eebf664686cad595b574d620fb48d83ee8f80179bae0e01a701 -->

- **Website files:** choose the local repository folder, select a file, edit and save. Open folder gives access to assets and other files. Review changes and deploy the website through your hosting provider for them to appear online.

- **Stock and drag ordering:** apply `supabase/migrations/20261227000009_admin_stock_and_reorder.sql` once after the previous migrations, then rebuild the admin application. Products may have a non-negative stock quantity or an empty, unrecorded value. Stock is visible to authenticated users for visible products and editable only by store administrators. Recording stock does not reduce quantities or restrict checkout. Drag a row's handle above or below another row in Categories, Slides, Page content, or Contact methods to save the order. Image previews support JPG, PNG, and WebP up to 10 MB and 16 million pixels; larger images may be uploaded but cannot be previewed.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:d2418091912e889f0cab8f7b5a81a3cde25bb40da5c7d725e35650beec695897 -->

- **Security settings:** administrators can update their own password and sign out their other sessions. The app requires a minimum of 12 characters, an uppercase letter, a number, and a symbol when changing a password; configure any account-wide password policy in Supabase Auth. The app attempts to update the encrypted saved sign-in after a password change. Revoked sessions' existing access tokens can remain valid until expiration. Auto-logout after 30 minutes without app input is enabled by default and can be changed for this Windows account. Unsaved website edits are retained in memory until the same account signs back in; they are lost if the app is closed after confirming discard. A failed network logout still signs out locally, but the server session may remain active until expiry.

- **Search and new orders:** the header searches products, categories, slides, orders, About/Contact content, and contact methods. Results are limited to 100. The new-order count refreshes every minute while the app is idle and whenever orders are refreshed.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->
