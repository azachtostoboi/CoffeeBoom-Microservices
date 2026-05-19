"use client";

import { FormEvent, type ReactNode, useEffect, useMemo, useState } from "react";
import {
  Boxes,
  Coffee,
  KeyRound,
  LogIn,
  Network,
  PackagePlus,
  RefreshCcw,
  Send,
  ShieldCheck,
  ShoppingCart,
  Workflow
} from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5220";

type Product = {
  id: number;
  name: string;
  category: string;
  price: number;
  stock: number;
};

type Order = {
  id: number;
  customerName: string;
  orderType: string;
  tableNumber: number | null;
  totalAmount: number;
  usedBonusPoints: number;
  earnedBonusPoints: number;
  createdAt: string;
  items: OrderItem[];
};

type OrderItem = {
  productId: number;
  productName: string;
  unitPrice: number;
  quantity: number;
};

type AuthResponse = {
  token: string;
  email: string;
  role: string;
  bonusPoints: number;
};

type Message = {
  tone: "ok" | "error" | "info";
  text: string;
};

async function apiRequest<T>(path: string, init?: RequestInit, token?: string): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...init?.headers
    }
  });

  if (!response.ok) {
    const body = await response.text();
    throw new Error(body || `${response.status} ${response.statusText}`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

function money(value: number) {
  return new Intl.NumberFormat("ru-KZ", {
    style: "currency",
    currency: "KZT",
    maximumFractionDigits: 0
  }).format(value);
}

export default function Home() {
  const [tab, setTab] = useState<"catalog" | "orders" | "identity" | "flow">("catalog");
  const [products, setProducts] = useState<Product[]>([]);
  const [orders, setOrders] = useState<Order[]>([]);
  const [message, setMessage] = useState<Message>({ tone: "info", text: "Gateway: " + API_BASE_URL });
  const [token, setToken] = useState("");
  const [auth, setAuth] = useState<AuthResponse | null>(null);
  const [filters, setFilters] = useState({
    search: "",
    category: "",
    sortBy: "name",
    onlyInStock: false
  });
  const [newProduct, setNewProduct] = useState({
    name: "",
    category: "Coffee",
    price: 1200,
    stock: 10
  });
  const [orderForm, setOrderForm] = useState({
    customerName: "Mukha",
    orderType: "Takeaway",
    tableNumber: "",
    usedBonusPoints: 0
  });
  const [quantities, setQuantities] = useState<Record<number, number>>({});
  const [registerForm, setRegisterForm] = useState({
    fullName: "Mukha Admin",
    email: "admin@coffeeboom.kz",
    password: "12345",
    role: "Admin"
  });
  const [loginForm, setLoginForm] = useState({
    email: "admin@coffeeboom.kz",
    password: "12345"
  });

  const totalStock = useMemo(() => products.reduce((sum, product) => sum + product.stock, 0), [products]);
  const selectedItems = useMemo(
    () =>
      products
        .filter((product) => (quantities[product.id] ?? 0) > 0)
        .map((product) => ({
          productId: product.id,
          productName: product.name,
          unitPrice: product.price,
          quantity: quantities[product.id]
        })),
    [products, quantities]
  );
  const orderTotal = selectedItems.reduce((sum, item) => sum + item.unitPrice * item.quantity, 0);

  async function refreshProducts() {
    const params = new URLSearchParams();
    if (filters.search) params.set("search", filters.search);
    if (filters.category) params.set("category", filters.category);
    if (filters.sortBy) params.set("sortBy", filters.sortBy);
    if (filters.onlyInStock) params.set("onlyInStock", "true");

    const data = await apiRequest<Product[]>(`/catalog?${params.toString()}`);
    setProducts(data);
  }

  async function refreshOrders() {
    const data = await apiRequest<Order[]>("/orders");
    setOrders(data);
  }

  useEffect(() => {
    refreshProducts().catch((error) => setMessage({ tone: "error", text: error.message }));
    refreshOrders().catch(() => undefined);
  }, []);

  async function handleCreateProduct(event: FormEvent) {
    event.preventDefault();
    try {
      await apiRequest<Product>("/catalog", {
        method: "POST",
        body: JSON.stringify(newProduct)
      });
      setNewProduct({ name: "", category: "Coffee", price: 1200, stock: 10 });
      await refreshProducts();
      setMessage({ tone: "ok", text: "Product saved and Redis cache invalidated." });
    } catch (error) {
      setMessage({ tone: "error", text: error instanceof Error ? error.message : "Product request failed." });
    }
  }

  async function handleCreateOrder(event: FormEvent) {
    event.preventDefault();
    try {
      const payload = {
        customerName: orderForm.customerName,
        orderType: orderForm.orderType,
        tableNumber: orderForm.orderType === "DineIn" ? Number(orderForm.tableNumber) : null,
        usedBonusPoints: Number(orderForm.usedBonusPoints),
        items: selectedItems
      };

      const order = await apiRequest<Order>("/orders", {
        method: "POST",
        body: JSON.stringify(payload)
      });

      setQuantities({});
      await refreshProducts();
      await refreshOrders();
      setMessage({ tone: "ok", text: `Order #${order.id} created. Stock update event was published.` });
    } catch (error) {
      setMessage({ tone: "error", text: error instanceof Error ? error.message : "Order request failed." });
    }
  }

  async function handleRegister(event: FormEvent) {
    event.preventDefault();
    try {
      await apiRequest("/auth/register", {
        method: "POST",
        body: JSON.stringify(registerForm)
      });
      setMessage({ tone: "ok", text: "User registered." });
    } catch (error) {
      setMessage({ tone: "error", text: error instanceof Error ? error.message : "Register request failed." });
    }
  }

  async function handleLogin(event: FormEvent) {
    event.preventDefault();
    try {
      const response = await apiRequest<AuthResponse>("/auth/login", {
        method: "POST",
        body: JSON.stringify(loginForm)
      });
      setAuth(response);
      setToken(response.token);
      setMessage({ tone: "ok", text: `Signed in as ${response.email} (${response.role}).` });
    } catch (error) {
      setMessage({ tone: "error", text: error instanceof Error ? error.message : "Login request failed." });
    }
  }

  async function callProtected(path: "/auth/profile" | "/auth/admin-only") {
    try {
      const response = await apiRequest<unknown>(path, {}, token);
      setMessage({ tone: "ok", text: JSON.stringify(response) });
    } catch (error) {
      setMessage({ tone: "error", text: error instanceof Error ? error.message : "Protected request failed." });
    }
  }

  return (
    <main className="min-h-screen px-4 py-5 md:px-8">
      <div className="mx-auto flex max-w-7xl flex-col gap-5">
        <header className="flex flex-col gap-4 border-b pb-5 md:flex-row md:items-end md:justify-between">
          <div>
            <div className="mb-3 flex items-center gap-2">
              <span className="flex h-10 w-10 items-center justify-center rounded-md bg-primary text-primary-foreground">
                <Coffee className="h-5 w-5" />
              </span>
              <Badge>CoffeeBoom Microservices</Badge>
            </div>
            <h1 className="text-3xl font-semibold tracking-normal md:text-4xl">Operations Console</h1>
          </div>
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={() => refreshProducts()}>
              <RefreshCcw className="h-4 w-4" />
              Refresh catalog
            </Button>
            <Button variant="outline" onClick={() => refreshOrders()}>
              <ShoppingCart className="h-4 w-4" />
              Refresh orders
            </Button>
          </div>
        </header>

        <section className="grid gap-3 md:grid-cols-4">
          <Metric icon={<Boxes className="h-4 w-4" />} label="Products" value={products.length.toString()} />
          <Metric icon={<PackagePlus className="h-4 w-4" />} label="Stock units" value={totalStock.toString()} />
          <Metric icon={<ShoppingCart className="h-4 w-4" />} label="Orders" value={orders.length.toString()} />
          <Metric icon={<ShieldCheck className="h-4 w-4" />} label="Session" value={auth?.role ?? "Guest"} />
        </section>

        <div
          className={
            "rounded-md border px-4 py-3 text-sm " +
            (message.tone === "error"
              ? "border-destructive bg-destructive/10 text-destructive"
              : message.tone === "ok"
                ? "border-primary bg-primary/10 text-primary"
                : "bg-card")
          }
        >
          {message.text}
        </div>

        <nav className="flex flex-wrap gap-2">
          <TabButton active={tab === "catalog"} onClick={() => setTab("catalog")} icon={<Boxes className="h-4 w-4" />}>
            Catalog
          </TabButton>
          <TabButton active={tab === "orders"} onClick={() => setTab("orders")} icon={<ShoppingCart className="h-4 w-4" />}>
            Orders
          </TabButton>
          <TabButton active={tab === "identity"} onClick={() => setTab("identity")} icon={<KeyRound className="h-4 w-4" />}>
            Identity
          </TabButton>
          <TabButton active={tab === "flow"} onClick={() => setTab("flow")} icon={<Workflow className="h-4 w-4" />}>
            Flow
          </TabButton>
        </nav>

        {tab === "catalog" && (
          <section className="grid gap-4 lg:grid-cols-[1fr_360px]">
            <Card>
              <CardHeader>
                <CardTitle>Catalog</CardTitle>
                <CardDescription>Products are served through Gateway → CatalogService → PostgreSQL/Redis.</CardDescription>
              </CardHeader>
              <CardContent className="space-y-4">
                <div className="grid gap-3 md:grid-cols-5">
                  <Field label="Search">
                    <Input
                      value={filters.search}
                      onChange={(event) => setFilters({ ...filters, search: event.target.value })}
                      placeholder="name or category"
                    />
                  </Field>
                  <Field label="Category">
                    <Input
                      value={filters.category}
                      onChange={(event) => setFilters({ ...filters, category: event.target.value })}
                      placeholder="Coffee"
                    />
                  </Field>
                  <Field label="Sort">
                    <Select value={filters.sortBy} onChange={(event) => setFilters({ ...filters, sortBy: event.target.value })}>
                      <option value="name">Name</option>
                      <option value="price">Price</option>
                      <option value="stock">Stock</option>
                    </Select>
                  </Field>
                  <label className="flex items-end gap-2 pb-2 text-sm">
                    <input
                      type="checkbox"
                      checked={filters.onlyInStock}
                      onChange={(event) => setFilters({ ...filters, onlyInStock: event.target.checked })}
                    />
                    In stock
                  </label>
                  <div className="flex items-end">
                    <Button className="w-full" onClick={() => refreshProducts()}>
                      Apply
                    </Button>
                  </div>
                </div>

                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>Name</TableHead>
                      <TableHead>Category</TableHead>
                      <TableHead>Price</TableHead>
                      <TableHead>Stock</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {products.map((product) => (
                      <TableRow key={product.id}>
                        <TableCell className="font-medium">{product.name}</TableCell>
                        <TableCell>{product.category}</TableCell>
                        <TableCell>{money(product.price)}</TableCell>
                        <TableCell>
                          <Badge className={product.stock < 5 ? "border-destructive text-destructive" : ""}>
                            {product.stock}
                          </Badge>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle>Add product</CardTitle>
                <CardDescription>CRUD path through CatalogService.</CardDescription>
              </CardHeader>
              <CardContent>
                <form className="space-y-3" onSubmit={handleCreateProduct}>
                  <Field label="Name">
                    <Input value={newProduct.name} onChange={(event) => setNewProduct({ ...newProduct, name: event.target.value })} />
                  </Field>
                  <Field label="Category">
                    <Input
                      value={newProduct.category}
                      onChange={(event) => setNewProduct({ ...newProduct, category: event.target.value })}
                    />
                  </Field>
                  <Field label="Price">
                    <Input
                      type="number"
                      value={newProduct.price}
                      onChange={(event) => setNewProduct({ ...newProduct, price: Number(event.target.value) })}
                    />
                  </Field>
                  <Field label="Stock">
                    <Input
                      type="number"
                      value={newProduct.stock}
                      onChange={(event) => setNewProduct({ ...newProduct, stock: Number(event.target.value) })}
                    />
                  </Field>
                  <Button type="submit" className="w-full">
                    <PackagePlus className="h-4 w-4" />
                    Save product
                  </Button>
                </form>
              </CardContent>
            </Card>
          </section>
        )}

        {tab === "orders" && (
          <section className="grid gap-4 lg:grid-cols-[420px_1fr]">
            <Card>
              <CardHeader>
                <CardTitle>Create order</CardTitle>
                <CardDescription>Ordering validates catalog stock before publishing RabbitMQ event.</CardDescription>
              </CardHeader>
              <CardContent>
                <form className="space-y-3" onSubmit={handleCreateOrder}>
                  <Field label="Customer">
                    <Input
                      value={orderForm.customerName}
                      onChange={(event) => setOrderForm({ ...orderForm, customerName: event.target.value })}
                    />
                  </Field>
                  <div className="grid grid-cols-2 gap-3">
                    <Field label="Type">
                      <Select
                        value={orderForm.orderType}
                        onChange={(event) => setOrderForm({ ...orderForm, orderType: event.target.value })}
                      >
                        <option value="Takeaway">Takeaway</option>
                        <option value="DineIn">DineIn</option>
                      </Select>
                    </Field>
                    <Field label="Table">
                      <Input
                        type="number"
                        value={orderForm.tableNumber}
                        disabled={orderForm.orderType !== "DineIn"}
                        onChange={(event) => setOrderForm({ ...orderForm, tableNumber: event.target.value })}
                      />
                    </Field>
                  </div>
                  <Field label="Bonus points">
                    <Input
                      type="number"
                      value={orderForm.usedBonusPoints}
                      onChange={(event) => setOrderForm({ ...orderForm, usedBonusPoints: Number(event.target.value) })}
                    />
                  </Field>

                  <div className="space-y-2 rounded-md border bg-background p-3">
                    {products.map((product) => (
                      <div key={product.id} className="grid grid-cols-[1fr_88px] items-center gap-3">
                        <div>
                          <div className="text-sm font-medium">{product.name}</div>
                          <div className="text-xs text-muted-foreground">
                            {money(product.price)} · stock {product.stock}
                          </div>
                        </div>
                        <Input
                          type="number"
                          min="0"
                          max={product.stock}
                          value={quantities[product.id] ?? 0}
                          onChange={(event) =>
                            setQuantities({
                              ...quantities,
                              [product.id]: Number(event.target.value)
                            })
                          }
                        />
                      </div>
                    ))}
                  </div>

                  <div className="flex items-center justify-between rounded-md bg-muted px-3 py-2 text-sm">
                    <span>Total</span>
                    <strong>{money(Math.max(0, orderTotal - Number(orderForm.usedBonusPoints)))}</strong>
                  </div>

                  <Button type="submit" className="w-full" disabled={selectedItems.length === 0}>
                    <Send className="h-4 w-4" />
                    Submit order
                  </Button>
                </form>
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle>Orders</CardTitle>
                <CardDescription>Saved in OrderingService PostgreSQL database.</CardDescription>
              </CardHeader>
              <CardContent>
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>ID</TableHead>
                      <TableHead>Customer</TableHead>
                      <TableHead>Type</TableHead>
                      <TableHead>Total</TableHead>
                      <TableHead>Items</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {orders.map((order) => (
                      <TableRow key={order.id}>
                        <TableCell>#{order.id}</TableCell>
                        <TableCell className="font-medium">{order.customerName}</TableCell>
                        <TableCell>{order.orderType}</TableCell>
                        <TableCell>{money(order.totalAmount)}</TableCell>
                        <TableCell>{order.items.map((item) => `${item.productName} × ${item.quantity}`).join(", ")}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </CardContent>
            </Card>
          </section>
        )}

        {tab === "identity" && (
          <section className="grid gap-4 lg:grid-cols-2">
            <Card>
              <CardHeader>
                <CardTitle>Register</CardTitle>
                <CardDescription>Password is stored as PBKDF2 hash.</CardDescription>
              </CardHeader>
              <CardContent>
                <form className="space-y-3" onSubmit={handleRegister}>
                  <Field label="Full name">
                    <Input value={registerForm.fullName} onChange={(event) => setRegisterForm({ ...registerForm, fullName: event.target.value })} />
                  </Field>
                  <Field label="Email">
                    <Input value={registerForm.email} onChange={(event) => setRegisterForm({ ...registerForm, email: event.target.value })} />
                  </Field>
                  <Field label="Password">
                    <Input
                      type="password"
                      value={registerForm.password}
                      onChange={(event) => setRegisterForm({ ...registerForm, password: event.target.value })}
                    />
                  </Field>
                  <Field label="Role">
                    <Select value={registerForm.role} onChange={(event) => setRegisterForm({ ...registerForm, role: event.target.value })}>
                      <option value="Admin">Admin</option>
                      <option value="User">User</option>
                    </Select>
                  </Field>
                  <Button type="submit" className="w-full">
                    <ShieldCheck className="h-4 w-4" />
                    Register
                  </Button>
                </form>
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle>Login</CardTitle>
                <CardDescription>JWT token unlocks profile and Admin route.</CardDescription>
              </CardHeader>
              <CardContent>
                <form className="space-y-3" onSubmit={handleLogin}>
                  <Field label="Email">
                    <Input value={loginForm.email} onChange={(event) => setLoginForm({ ...loginForm, email: event.target.value })} />
                  </Field>
                  <Field label="Password">
                    <Input
                      type="password"
                      value={loginForm.password}
                      onChange={(event) => setLoginForm({ ...loginForm, password: event.target.value })}
                    />
                  </Field>
                  <Button type="submit" className="w-full">
                    <LogIn className="h-4 w-4" />
                    Login
                  </Button>
                </form>

                <div className="mt-4 grid gap-2 sm:grid-cols-2">
                  <Button variant="outline" disabled={!token} onClick={() => callProtected("/auth/profile")}>
                    Profile
                  </Button>
                  <Button variant="outline" disabled={!token} onClick={() => callProtected("/auth/admin-only")}>
                    Admin route
                  </Button>
                </div>
              </CardContent>
            </Card>
          </section>
        )}

        {tab === "flow" && <ArchitectureFlow />}
      </div>
    </main>
  );
}

function Metric({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return (
    <Card>
      <CardContent className="flex items-center justify-between p-4">
        <div>
          <div className="text-xs font-medium uppercase tracking-[0.08em] text-muted-foreground">{label}</div>
          <div className="mt-1 text-2xl font-semibold">{value}</div>
        </div>
        <div className="flex h-9 w-9 items-center justify-center rounded-md bg-muted">{icon}</div>
      </CardContent>
    </Card>
  );
}

function TabButton({
  active,
  onClick,
  icon,
  children
}: {
  active: boolean;
  onClick: () => void;
  icon: ReactNode;
  children: ReactNode;
}) {
  return (
    <Button variant={active ? "default" : "outline"} onClick={onClick}>
      {icon}
      {children}
    </Button>
  );
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="space-y-1.5">
      <Label>{label}</Label>
      {children}
    </div>
  );
}

function ArchitectureFlow() {
  const nodes = [
    { title: "Frontend", subtitle: "Next.js demo", icon: Network },
    { title: "API Gateway", subtitle: "YARP routes", icon: Workflow },
    { title: "Services", subtitle: "Catalog · Ordering · Identity", icon: Boxes },
    { title: "Infrastructure", subtitle: "PostgreSQL · Redis · RabbitMQ", icon: PackagePlus }
  ];

  return (
    <section className="grid gap-4 lg:grid-cols-[1fr_380px]">
      <Card>
        <CardHeader>
          <CardTitle>Runtime flow</CardTitle>
          <CardDescription>Single entry point, separate service databases, async stock update.</CardDescription>
        </CardHeader>
        <CardContent>
          <div className="grid gap-3 md:grid-cols-4">
            {nodes.map((node, index) => {
              const Icon = node.icon;
              return (
                <div key={node.title} className="relative rounded-lg border bg-background p-4">
                  <Icon className="mb-6 h-5 w-5 text-primary" />
                  <div className="font-semibold">{node.title}</div>
                  <div className="mt-1 text-sm text-muted-foreground">{node.subtitle}</div>
                  {index < nodes.length - 1 && (
                    <div className="absolute -right-4 top-1/2 hidden h-px w-5 bg-border md:block" />
                  )}
                </div>
              );
            })}
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Defense checkpoints</CardTitle>
          <CardDescription>Evidence to show during live demo.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-3 text-sm">
          {[
            "Catalog CRUD with LINQ filters and Redis cache invalidation",
            "Ordering validates stock before saving and publishes OrderCreatedEvent",
            "Catalog consumes RabbitMQ event and decreases stock",
            "Identity issues JWT and protects Admin route",
            "xUnit/Moq coverage command passes above assignment target"
          ].map((item) => (
            <div key={item} className="flex gap-2">
              <ShieldCheck className="mt-0.5 h-4 w-4 text-primary" />
              <span>{item}</span>
            </div>
          ))}
        </CardContent>
      </Card>
    </section>
  );
}
