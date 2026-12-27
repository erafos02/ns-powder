<!-- coderabbit-ai-generated:v1 -->

# NutrinSports store

The storefront reads active products and submits orders to Supabase. It does not process payments. The database starts empty; add real products before opening the store.

## Configure Supabase

1. Create or choose a Supabase project. In its SQL editor, review and run `supabase/migrations/20261227000000_store.sql` once. The script creates new tables and should only be run after checking for existing tables with those names.
2. Add real products to `public.products` in the Supabase dashboard. Set `name`, `detail`, `price` (INR), optionally `original_price` and `image_url`, and set `active` to true when ready to sell. Only active products are public.
3. Set the project URL and legacy public anon key in `supabase-config.js`. This file is served publicly: never put a service-role or secret key in it.
4. Run `npm install` and `npm start`, and serve the site over HTTPS in production.

Orders and their line items appear in the Supabase dashboard under `orders` and `order_items`. Public clients cannot read either table. The order function validates product availability and prices inside the database and records the product details at the time of ordering. Customers receive an order reference; the store must arrange payment and delivery separately.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:7c4e55dd07a473b71108dda64629f3c9e025adffc4211e694236d7ddf524d3a3 -->

The cart is stored in the customer's browser. A failed catalog request leaves it intact. If an order request cannot be confirmed, retrying the same details on the checkout page uses the same order reference to avoid duplicate orders. Check the dashboard before starting a new order after an uncertain result.

## Set up order tracking

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:abda561233d2ea75afcc72559957252c2dece18779eec8afdf8ae85d78270b0b -->

Tracking requires the order reference migration (`20261227000003_categories_order_references.sql`), the tracking CAPTCHA migration (`20261227000004_tracking_captcha.sql`), and a deployed Supabase Edge Function. Run the migrations in order in the same project.

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:864b37e6ea6ddde680646875efad1554304ac315e6e83c93b64a4683c4f32462 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:632b3995a5c3744254d4a42ac7d7092b821cc33f6acf2694f0582618212f8744 -->

With the Supabase CLI linked to the intended project, deploy the function with `supabase functions deploy track-order --no-verify-jwt`.

<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:254dedd36c62480c8ec54f9bb7c73920a96d888252703628329b0328a794fc18 -->

<!-- /coderabbit-ai-generated:v1 -->

The function uses Supabase's automatically provided `SUPABASE_URL` and `SUPABASE_SERVICE_ROLE_KEY`; never put the service role key in client code. Publish the updated website after deployment.

<!-- /coderabbit-ai-generated:v1 --> <!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:2ff552388c9f55f7c58617fce1b6a41cf553c20ee5eea65523ffa10c53021491 -->

The function verifies a single-use, five-minute arithmetic challenge before looking up an order and returns only its status when both reference and phone match. Simple arithmetic challenges provide limited protection against automated requests; use rate limiting or stronger bot protection if needed.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:9c4f7d97f01940f835402d3bcdb9dd3199e76703644ec3266b3b8b497a6f96cb -->

<!-- /coderabbit-ai-generated:v1 -->

Spaces and hyphens in phone numbers are ignored; include the same country code used at checkout. Test a real order and an incorrect phone after deployment.

<!-- /coderabbit-ai-generated:v1 -->


<!-- /coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:1e5c9db3fb0d64f6da2b546879ed80f3fa69845e38d8acf453aae496b3160d30 -->

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:7ee1f9ae1a51e0e5d762ae5eda00fc1a5a092d50a81a1a49924af464922812ad -->

For the Windows administration app and build instructions, see [windows-admin/README.md](windows-admin/README.md).

## Customer accounts

Customer sign-in uses Supabase Auth with email and password. Enable the email provider and, if customers should create accounts, enable sign-ups in the project’s Auth settings. Add the deployed `account.html` URL to the allowed redirect URLs for email confirmation. Customers can still check out and track orders using their order reference and phone number.

The browser client is served from `assets/vendor/supabase-2.121.0.js`; when updating `@supabase/supabase-js`, update that file and its license from the installed package before deploying.

<!-- /coderabbit-ai-generated:v1 -->

<!-- /coderabbit-ai-generated:v1 -->
