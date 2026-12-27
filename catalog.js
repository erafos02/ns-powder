const catalog = Object.create(null);
const supabaseConfig = window.SUPABASE_CONFIG;

async function supabaseRequest(path, options = {}) {
  if (!supabaseConfig?.url || !supabaseConfig?.anonKey) throw new Error('Store is not configured');
  const response = await fetch(`${supabaseConfig.url.replace(/\/$/, '')}/rest/v1/${path}`, {
    ...options,
    headers: { apikey: supabaseConfig.anonKey, Authorization: `Bearer ${supabaseConfig.anonKey}`, 'Content-Type': 'application/json', ...options.headers }
  });
  if (!response.ok) throw new Error('Store request failed');
  return response.json();
}

async function loadCatalog() {
  const products = await supabaseRequest('products?select=id,name,detail,price,original_price,image_url,category_id&active=eq.true&order=name.asc');
  for (const product of products) {
    catalog[product.id] = { ...product, price: Number(product.price), originalPrice: product.original_price == null ? null : Number(product.original_price) };
  }
  return products;
}
