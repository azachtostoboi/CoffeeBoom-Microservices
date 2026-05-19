using System.Net.Http;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGateway;

public sealed class GatewaySwaggerDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        swaggerDoc.Tags = new HashSet<OpenApiTag>
        {
            new OpenApiTag { Name = "Catalog", Description = "Products, stock, filtering and Redis-backed catalog reads." },
            new OpenApiTag { Name = "Orders", Description = "Order creation, business rules and OrderCreated event publication." },
            new OpenApiTag { Name = "Identity", Description = "Registration, login, JWT profile and Admin role checks." }
        };

        AddCatalog(swaggerDoc);
        AddOrders(swaggerDoc);
        AddIdentity(swaggerDoc);
    }

    private static void AddCatalog(OpenApiDocument document)
    {
        Add(document, "/catalog", HttpMethod.Get, "Catalog", "Get products", "Returns products with optional LINQ filters and Redis cache when no filters are used.",
            parameters:
            [
                Query("search", "Search by product name or category."),
                Query("category", "Filter by exact category."),
                Query("minPrice", "Minimum price.", JsonSchemaType.Number),
                Query("maxPrice", "Maximum price.", JsonSchemaType.Number),
                Query("onlyInStock", "Return only products with stock greater than zero.", JsonSchemaType.Boolean),
                Query("sortBy", "Sort field: name, price or stock."),
                Query("descending", "Sort direction.", JsonSchemaType.Boolean)
            ]);

        Add(document, "/catalog/{id}", HttpMethod.Get, "Catalog", "Get product by id", "Returns a single product by id.",
            parameters: [PathId()]);

        Add(document, "/catalog", HttpMethod.Post, "Catalog", "Create product", "Creates a product and clears the Redis catalog cache.",
            requestBody: JsonBody("Product payload.", ProductSchema()),
            responses: Responses(("201", "Product created."), ("400", "Invalid product payload.")));

        Add(document, "/catalog/{id}", HttpMethod.Put, "Catalog", "Update product", "Updates a product and clears the Redis catalog cache.",
            parameters: [PathId()],
            requestBody: JsonBody("Updated product payload.", ProductSchema()),
            responses: Responses(("204", "Product updated."), ("400", "Invalid product payload."), ("404", "Product not found.")));

        Add(document, "/catalog/{id}", HttpMethod.Delete, "Catalog", "Delete product", "Deletes a product and clears the Redis catalog cache.",
            parameters: [PathId()],
            responses: Responses(("204", "Product deleted."), ("404", "Product not found.")));
    }

    private static void AddOrders(OpenApiDocument document)
    {
        Add(document, "/orders", HttpMethod.Get, "Orders", "Get orders", "Returns all orders with their items.");

        Add(document, "/orders/{id}", HttpMethod.Get, "Orders", "Get order by id", "Returns one order with items.",
            parameters: [PathId()]);

        Add(document, "/orders", HttpMethod.Post, "Orders", "Create order", "Validates order rules, checks Catalog stock, saves order and publishes OrderCreated to RabbitMQ.",
            requestBody: JsonBody("Order creation payload.", CreateOrderSchema()),
            responses: Responses(("201", "Order created."), ("400", "Business rule validation failed.")));
    }

    private static void AddIdentity(OpenApiDocument document)
    {
        Add(document, "/auth/register", HttpMethod.Post, "Identity", "Register user", "Registers a user with Admin or User role and stores a password hash.",
            requestBody: JsonBody("Registration payload.", RegisterSchema()),
            responses: Responses(("201", "User registered."), ("400", "Invalid registration payload.")));

        Add(document, "/auth/login", HttpMethod.Post, "Identity", "Login", "Authenticates credentials and returns JWT token with role information.",
            requestBody: JsonBody("Login credentials.", LoginSchema()),
            responses: Responses(("200", "JWT token returned."), ("401", "Invalid email or password.")));

        Add(document, "/auth/profile", HttpMethod.Get, "Identity", "JWT profile", "Returns claims from a valid JWT token.",
            parameters: [BearerHeader()],
            responses: Responses(("200", "Token is valid."), ("401", "Missing or invalid token.")));

        Add(document, "/auth/admin-only", HttpMethod.Get, "Identity", "Admin-only check", "Checks role-based authorization for Admin users.",
            parameters: [BearerHeader()],
            responses: Responses(("200", "Admin access confirmed."), ("401", "Missing or invalid token."), ("403", "Authenticated user is not Admin.")));
    }

    private static void Add(
        OpenApiDocument document,
        string path,
        HttpMethod method,
        string tag,
        string summary,
        string description,
        IList<IOpenApiParameter>? parameters = null,
        OpenApiRequestBody? requestBody = null,
        OpenApiResponses? responses = null)
    {
        if (!document.Paths.TryGetValue(path, out var existingPathItem) || existingPathItem is not OpenApiPathItem pathItem)
        {
            pathItem = new OpenApiPathItem();
            document.Paths[path] = pathItem;
        }

        pathItem.AddOperation(method, new OpenApiOperation
        {
            Tags = new HashSet<OpenApiTagReference>
            {
                new(tag, document, externalResource: null)
            },
            Summary = summary,
            Description = description,
            Parameters = parameters ?? [],
            RequestBody = requestBody,
            Responses = responses ?? Responses(("200", "OK"))
        });
    }

    private static OpenApiParameter Query(string name, string description, JsonSchemaType type = JsonSchemaType.String)
    {
        return new OpenApiParameter
        {
            Name = name,
            In = ParameterLocation.Query,
            Description = description,
            Required = false,
            Schema = Schema(type)
        };
    }

    private static OpenApiParameter PathId()
    {
        return new OpenApiParameter
        {
            Name = "id",
            In = ParameterLocation.Path,
            Description = "Resource id.",
            Required = true,
            Schema = Schema(JsonSchemaType.Integer, "int32")
        };
    }

    private static OpenApiParameter BearerHeader()
    {
        return new OpenApiParameter
        {
            Name = "Authorization",
            In = ParameterLocation.Header,
            Description = "JWT token in format: Bearer <token>.",
            Required = true,
            Schema = Schema(JsonSchemaType.String)
        };
    }

    private static OpenApiRequestBody JsonBody(string description, OpenApiSchema schema)
    {
        return new OpenApiRequestBody
        {
            Description = description,
            Required = true,
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/json"] = new()
                {
                    Schema = schema
                }
            }
        };
    }

    private static OpenApiResponses Responses(params (string Code, string Description)[] values)
    {
        var responses = new OpenApiResponses();

        foreach (var (code, description) in values)
        {
            responses[code] = new OpenApiResponse
            {
                Description = description
            };
        }

        return responses;
    }

    private static OpenApiSchema ProductSchema()
    {
        return ObjectSchema(new Dictionary<string, IOpenApiSchema>
        {
            ["id"] = Schema(JsonSchemaType.Integer, "int32", readOnly: true),
            ["name"] = Schema(JsonSchemaType.String),
            ["category"] = Schema(JsonSchemaType.String),
            ["price"] = Schema(JsonSchemaType.Number, "decimal"),
            ["stock"] = Schema(JsonSchemaType.Integer, "int32")
        }, required: new HashSet<string> { "name", "category", "price", "stock" });
    }

    private static OpenApiSchema CreateOrderSchema()
    {
        return ObjectSchema(new Dictionary<string, IOpenApiSchema>
        {
            ["customerName"] = Schema(JsonSchemaType.String),
            ["orderType"] = Schema(JsonSchemaType.String, description: "DineIn or Takeaway."),
            ["tableNumber"] = Schema(JsonSchemaType.Integer, "int32", nullable: true),
            ["usedBonusPoints"] = Schema(JsonSchemaType.Integer, "int32"),
            ["items"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Array,
                Items = ObjectSchema(new Dictionary<string, IOpenApiSchema>
                {
                    ["productId"] = Schema(JsonSchemaType.Integer, "int32"),
                    ["productName"] = Schema(JsonSchemaType.String),
                    ["unitPrice"] = Schema(JsonSchemaType.Number, "decimal"),
                    ["quantity"] = Schema(JsonSchemaType.Integer, "int32")
                }, required: new HashSet<string> { "productId", "productName", "unitPrice", "quantity" })
            }
        }, required: new HashSet<string> { "customerName", "orderType", "usedBonusPoints", "items" });
    }

    private static OpenApiSchema RegisterSchema()
    {
        return ObjectSchema(new Dictionary<string, IOpenApiSchema>
        {
            ["fullName"] = Schema(JsonSchemaType.String),
            ["email"] = Schema(JsonSchemaType.String, "email"),
            ["password"] = Schema(JsonSchemaType.String, "password"),
            ["role"] = Schema(JsonSchemaType.String, description: "Admin or User.")
        }, required: new HashSet<string> { "fullName", "email", "password", "role" });
    }

    private static OpenApiSchema LoginSchema()
    {
        return ObjectSchema(new Dictionary<string, IOpenApiSchema>
        {
            ["email"] = Schema(JsonSchemaType.String, "email"),
            ["password"] = Schema(JsonSchemaType.String, "password")
        }, required: new HashSet<string> { "email", "password" });
    }

    private static OpenApiSchema ObjectSchema(
        IDictionary<string, IOpenApiSchema> properties,
        ISet<string>? required = null)
    {
        return new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = properties,
            Required = required ?? new HashSet<string>()
        };
    }

    private static OpenApiSchema Schema(
        JsonSchemaType type,
        string? format = null,
        string? description = null,
        bool readOnly = false,
        bool nullable = false)
    {
        var schemaType = nullable
            ? type | JsonSchemaType.Null
            : type;

        return new OpenApiSchema
        {
            Type = schemaType,
            Format = format,
            Description = description,
            ReadOnly = readOnly
        };
    }
}
