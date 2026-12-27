<!-- coderabbit-ai-generated:v1 -->

# NutrinSports store

The storefront reads active products and submits orders to Supabase. It does not process payments. The database starts empty; add real products before opening the store.

## Configure Supabase

1. Create or choose a Supabase project. In its SQL editor, review and run `supabase/migrations/20261227000000_store.sql` once. The script creates new tables and should only be run after checking for existing tables with those names.
2. Add real products to `public.products` in the Supabase dashboard. Set `name`, `detail`, `price` (INR), optionally `original_price` and `image_url`, and set `active` to true when ready to sell. Only active products are public.
3. Set the project URL and legacy public anon key in `supabase-config.js`. This file is served publicly: never put a service-role or secret key in it.
4. Run `npm install` and `npm start`, and serve the site over HTTPS in production.

Orders and their line items appear in the Supabase dashboard under `orders` and `order_items`. Public clients cannot read either table. The order function validates product availability and prices inside the database and records the product details at the time of ordering. Customers receive an order reference; the store must arrange payment and delivery separately.

The cart is stored in the customer's browser. A failed catalog request leaves it intact. If an order request cannot be confirmed, retrying the same details on the checkout page uses the same order reference to avoid duplicate orders. Check the dashboard before starting a new order after an uncertain result.

<!-- coderabbit-ai-generated:v1 -->

<!-- coderabbit-ai-generated-section:v1:1e5c9db3fb0d64f6da2b546879ed80f3fa69845e38d8acf453aae496b3160d30 -->

For the Windows administration app and build instructions, see [windows-admin/README.md](windows-admin/README.md).

<!-- /coderabbit-ai-generated:v1 -->
