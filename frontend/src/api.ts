export type MoneyDto = { amount: number; currency: string };
export type ProductVariant = { id: string; sku: string; barcode: string; price: MoneyDto; compareAtPrice?: MoneyDto | null; optionValues: Record<string, string> };
export type Product = { id: string; title: string; slug: string; description: string; status: "Draft" | "Active" | "Archived" | number; variants: ProductVariant[] };
export type PagedResult<T> = { items: T[]; page: number; pageSize: number; total: number; totalPages: number };
export type Cart = { id: string; customerId?: string | null; expiresAt: string; lines: { id: string; variantId: string; sku: string; title: string; quantity: number; unitPrice: number; currency: string }[] };
export type OrderLine = { id: string; variantId: string; sku: string; title: string; quantity: number; quantityFulfilled: number; quantityRefunded: number; unitPrice: number };
export type Order = { id: string; email: string; status: string | number; financialStatus: string | number; total: number; currency: string; lines: OrderLine[]; timeline: { createdAt: string; type: string; message: string }[] };
export type Dashboard = {
  sales: { date: string; sales: number }[];
  ordersByStatus: { status: string; count: number }[];
  topProducts: { sku: string; title: string; units: number }[];
  lowStock: { variantId: string; sku: string; available: number }[];
};

const apiBase = "/api/v1";

export function getToken() {
  return localStorage.getItem("accessToken");
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("Content-Type", "application/json");
  const token = getToken();
  if (token) headers.set("Authorization", `Bearer ${token}`);

  const response = await fetch(`${apiBase}${path}`, { ...init, headers });
  if (!response.ok) {
    const problem = await response.json().catch(() => ({ title: response.statusText }));
    throw new Error(problem.detail ?? problem.title ?? "Request failed");
  }
  return response.status === 204 ? (undefined as T) : response.json();
}

export const client = {
  login: (email: string, password: string) =>
    api<{ accessToken: string; refreshToken: string; accessTokenExpiresAt: string }>("/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password })
    }),
  products: (search = "") => api<PagedResult<Product>>(`/products?pageSize=50&search=${encodeURIComponent(search)}&status=Active`),
  adminProducts: () => api<PagedResult<Product>>("/products?pageSize=50"),
  createProduct: (body: unknown) => api<Product>("/products", { method: "POST", body: JSON.stringify(body) }),
  createCart: () => api<Cart>("/carts", { method: "POST", body: JSON.stringify({ guestKey: crypto.randomUUID() }) }),
  addCartLine: (cartId: string, variantId: string, quantity: number) =>
    api<Cart>(`/carts/${cartId}/lines`, { method: "POST", body: JSON.stringify({ variantId, quantity }) }),
  checkout: (body: unknown) => api<Order>("/orders/checkout", { method: "POST", body: JSON.stringify(body) }),
  orders: () => api<PagedResult<Order>>("/orders?pageSize=50"),
  refund: (orderId: string, lineId: string, quantity: number) =>
    api<Order>(`/orders/${orderId}/refunds`, {
      method: "POST",
      body: JSON.stringify({ idempotencyKey: crypto.randomUUID(), restock: true, lines: [{ orderLineId: lineId, quantity }] })
    }),
  dashboard: () => api<Dashboard>("/dashboard")
};
