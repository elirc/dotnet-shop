import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { Link, NavLink, Route, Routes } from "react-router-dom";
import { z } from "zod";
import { Cart, client, Order, Product } from "./api";

function AsyncState<T>({ query, children, empty }: { query: { isLoading: boolean; isError: boolean; error: unknown; data?: T }; children: (data: T) => JSX.Element; empty?: string }) {
  if (query.isLoading) return <div className="state">Loading...</div>;
  if (query.isError) return <div className="state error">{query.error instanceof Error ? query.error.message : "Something went wrong"}</div>;
  if (!query.data) return <div className="state">{empty ?? "No data yet."}</div>;
  return children(query.data);
}

function App() {
  return (
    <div className="shell">
      <aside className="sidebar">
        <Link to="/" className="brand">NetShopifyLite</Link>
        <NavLink to="/">Storefront</NavLink>
        <NavLink to="/admin/dashboard">Dashboard</NavLink>
        <NavLink to="/admin/products">Products</NavLink>
        <NavLink to="/admin/orders">Orders</NavLink>
        <NavLink to="/login">Login</NavLink>
      </aside>
      <main>
        <Routes>
          <Route path="/" element={<Storefront />} />
          <Route path="/login" element={<Login />} />
          <Route path="/admin/dashboard" element={<Dashboard />} />
          <Route path="/admin/products" element={<ProductsAdmin />} />
          <Route path="/admin/orders" element={<OrdersAdmin />} />
        </Routes>
      </main>
    </div>
  );
}

function Login() {
  const [message, setMessage] = useState("");
  const mutation = useMutation({
    mutationFn: ({ email, password }: { email: string; password: string }) => client.login(email, password),
    onSuccess: (data) => {
      localStorage.setItem("accessToken", data.accessToken);
      localStorage.setItem("refreshToken", data.refreshToken);
      setMessage("Logged in as admin.");
    },
    onError: (error) => setMessage(error instanceof Error ? error.message : "Login failed")
  });

  return (
    <section className="panel narrow">
      <h1>Admin Login</h1>
      <form onSubmit={(event) => {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        mutation.mutate({ email: String(form.get("email")), password: String(form.get("password")) });
      }}>
        <label>Email<input name="email" defaultValue="admin@netshop.local" /></label>
        <label>Password<input name="password" type="password" defaultValue="Passw0rd!" /></label>
        <button disabled={mutation.isPending}>Login</button>
      </form>
      {message && <p className="muted">{message}</p>}
    </section>
  );
}

function Storefront() {
  const products = useQuery({ queryKey: ["products"], queryFn: () => client.products() });
  const [cart, setCart] = useState<Cart | null>(null);
  const [order, setOrder] = useState<Order | null>(null);
  const cartTotal = useMemo(() => cart?.lines.reduce((sum, line) => sum + line.unitPrice * line.quantity, 0) ?? 0, [cart]);

  const createCart = useMutation({ mutationFn: client.createCart, onSuccess: setCart });
  const addLine = useMutation({
    mutationFn: async (variantId: string) => {
      const activeCart = cart ?? await client.createCart();
      return client.addCartLine(activeCart.id, variantId, 1);
    },
    onSuccess: setCart
  });
  const checkout = useMutation({
    mutationFn: () => {
      if (!cart) throw new Error("Cart is empty.");
      return client.checkout({
        cartId: cart.id,
        customerId: crypto.randomUUID(),
        email: "casey@example.com",
        discountCode: "WELCOME10",
        idempotencyKey: crypto.randomUUID()
      });
    },
    onSuccess: setOrder
  });

  return (
    <section>
      <div className="hero">
        <div>
          <p className="eyebrow">Simple storefront</p>
          <h1>Browse, cart, and checkout with fake payments.</h1>
        </div>
        <div className="cart">
          <strong>Cart</strong>
          {cart?.lines.length ? cart.lines.map(line => <p key={line.id}>{line.quantity} x {line.title}</p>) : <p className="muted">No items yet.</p>}
          <p>Total: ${cartTotal.toFixed(2)}</p>
          <button onClick={() => checkout.mutate()} disabled={!cart || checkout.isPending}>Checkout</button>
          {order && <p className="success">Order {String(order.status)}: ${order.total.toFixed(2)}</p>}
        </div>
      </div>

      <AsyncState query={products}>
        {(data) => (
          <div className="grid">
            {data.items.map(product => (
              <article className="product" key={product.id}>
                <div className="product-image">{product.title.slice(0, 2).toUpperCase()}</div>
                <h2>{product.title}</h2>
                <p>{product.description}</p>
                <span>${product.variants[0]?.price.amount.toFixed(2)}</span>
                <button onClick={() => addLine.mutate(product.variants[0].id)} disabled={createCart.isPending || addLine.isPending}>Add to cart</button>
              </article>
            ))}
          </div>
        )}
      </AsyncState>
    </section>
  );
}

function Dashboard() {
  const dashboard = useQuery({ queryKey: ["dashboard"], queryFn: client.dashboard });
  return (
    <section>
      <h1>Admin Dashboard</h1>
      <AsyncState query={dashboard}>
        {(data) => (
          <div className="dashboard">
            <Metric label="Sales" value={`$${data.sales.reduce((sum, x) => sum + x.sales, 0).toFixed(2)}`} />
            <Metric label="Open statuses" value={data.ordersByStatus.length.toString()} />
            <Metric label="Low stock" value={data.lowStock.length.toString()} />
            <div className="panel">
              <h2>Sales over time</h2>
              {data.sales.length ? data.sales.map(point => <div className="bar" key={point.date}><span>{point.date}</span><i style={{ width: `${Math.max(6, point.sales)}px` }} />${point.sales.toFixed(2)}</div>) : <p className="muted">No sales in range.</p>}
            </div>
            <div className="panel">
              <h2>Low stock</h2>
              {data.lowStock.map(item => <p key={item.variantId}>{item.sku}: {item.available} available</p>)}
            </div>
          </div>
        )}
      </AsyncState>
    </section>
  );
}

function Metric({ label, value }: { label: string; value: string }) {
  return <div className="metric"><span>{label}</span><strong>{value}</strong></div>;
}

const productSchema = z.object({
  title: z.string().min(2),
  slug: z.string().regex(/^[a-z0-9-]+$/),
  description: z.string().min(3),
  sku: z.string().min(2),
  price: z.coerce.number().nonnegative()
});

function ProductsAdmin() {
  const queryClient = useQueryClient();
  const products = useQuery({ queryKey: ["admin-products"], queryFn: client.adminProducts });
  const form = useForm<z.infer<typeof productSchema>>({ resolver: zodResolver(productSchema) });
  const createProduct = useMutation({
    mutationFn: (values: z.infer<typeof productSchema>) => client.createProduct({
      title: values.title,
      slug: values.slug,
      description: values.description,
      status: 1,
      variants: [{ sku: values.sku, barcode: "", price: values.price, compareAtPrice: null, currency: "USD", optionValues: { Default: "Default" } }]
    }),
    onSuccess: async () => {
      form.reset();
      await queryClient.invalidateQueries({ queryKey: ["admin-products"] });
    }
  });

  return (
    <section>
      <h1>Products</h1>
      <div className="split">
        <form className="panel" onSubmit={form.handleSubmit(values => createProduct.mutate(values))}>
          <h2>Create product</h2>
          <label>Title<input {...form.register("title")} /></label>
          <label>Slug<input {...form.register("slug")} /></label>
          <label>Description<textarea {...form.register("description")} /></label>
          <label>SKU<input {...form.register("sku")} /></label>
          <label>Price<input type="number" step="0.01" {...form.register("price")} /></label>
          <button disabled={createProduct.isPending}>Save product</button>
          {createProduct.error && <p className="error">{createProduct.error.message}</p>}
        </form>
        <AsyncState query={products}>
          {(data) => <ProductTable products={data.items} />}
        </AsyncState>
      </div>
    </section>
  );
}

function ProductTable({ products }: { products: Product[] }) {
  return (
    <div className="panel table-panel">
      <h2>Catalog</h2>
      <table>
        <thead><tr><th>Product</th><th>Status</th><th>SKU</th><th>Price</th></tr></thead>
        <tbody>
          {products.map(product => <tr key={product.id}><td>{product.title}</td><td>{String(product.status)}</td><td>{product.variants[0]?.sku}</td><td>${product.variants[0]?.price.amount.toFixed(2)}</td></tr>)}
        </tbody>
      </table>
    </div>
  );
}

function OrdersAdmin() {
  const queryClient = useQueryClient();
  const orders = useQuery({ queryKey: ["orders"], queryFn: client.orders });
  const refund = useMutation({
    mutationFn: ({ orderId, lineId }: { orderId: string; lineId: string }) => client.refund(orderId, lineId, 1),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["orders"] })
  });

  return (
    <section>
      <h1>Orders</h1>
      <AsyncState query={orders}>
        {(data) => (
          <div className="orders">
            {data.items.map(order => (
              <article className="panel" key={order.id}>
                <header className="row">
                  <div><strong>{order.email}</strong><p className="muted">{order.id}</p></div>
                  <span>${order.total.toFixed(2)} {order.currency}</span>
                </header>
                <p>Status: {String(order.status)} / {String(order.financialStatus)}</p>
                {order.lines.map(line => (
                  <div className="row line" key={line.id}>
                    <span>{line.quantity} x {line.title} ({line.sku})</span>
                    <button onClick={() => refund.mutate({ orderId: order.id, lineId: line.id })}>Refund 1</button>
                  </div>
                ))}
                <details>
                  <summary>Timeline</summary>
                  {order.timeline.map(event => <p key={`${event.createdAt}-${event.type}`}>{event.type}: {event.message}</p>)}
                </details>
              </article>
            ))}
          </div>
        )}
      </AsyncState>
    </section>
  );
}

export default App;
