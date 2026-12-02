# E-Commerce Backend API (.NET C#) 🛡️

Dự án API Server cho Hệ thống Thương mại Điện tử E-Commerce. Được xây dựng trên nền tảng **ASP.NET Core Web API**, chuẩn kiến trúc Clean Architecture / Vertical Slice Architecture.

---

## 📁 Cấu trúc Thư mục Solution

```text
ECommerce_BE/
└── ECommerce_API/
    ├── ECommerce_API.sln           # Visual Studio Solution file
    ├── ECommerce_API.csproj        # C# Project File
    ├── Domain/                     # Entities, Value Objects, Domain Interfaces
    ├── Features/                   # Vertical Slices (Endpoints, Handlers, DTOs)
    ├── Infrastructure/             # DbContext, Migrations, Repositories
    ├── Services/                   # Business Services & External Integrations
    ├── Middleware/                 # Exception Handling, Auth & Logging Middlewares
    ├── Program.cs                  # Entry point & Dependency Injection container
    └── appsettings.json            # Configuration values & Database Connection Strings
```

---

## 🛠 Công nghệ & Thư viện Chính

* **Framework**: .NET 8.0 / 9.0 (ASP.NET Core Web API)
* **ORM**: Entity Framework Core
* **Database**: SQL Server / PostgreSQL
* **Authentication**: JWT (JSON Web Tokens)
* **API Documentation**: Swagger / OpenAPI (Swashbuckle)

---

## 💻 Hướng dẫn Chạy Cục bộ (Local Development)

### 1. Yêu cầu Tiên quyết
* **.NET SDK**: phiên bản `8.0` hoặc mới hơn (`dotnet --version`)
* **Database**: SQL Server hoặc PostgreSQL
* **IDE**: Visual Studio 2022, JetBrains Rider, hoặc Visual Studio Code (với C# Dev Kit extension)

### 2. Cấu hình Môi trường
Mở file `ECommerce_API/appsettings.Development.json` và cập nhật chuỗi kết nối Database:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=ECommerceDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "Jwt": {
    "Secret": "YourSuperSecretKeyHereWhichIsLongEnough123456!",
    "Issuer": "ECommerceAPI",
    "Audience": "ECommerceApps"
  }
}
```

### 3. Cập nhật Database (EF Core Migrations)
Di chuyển vào thư mục `ECommerce_API` và chạy lệnh cập nhật DB Schema:

```bash
cd ECommerce_API
dotnet ef database update
```

### 4. Khởi chạy Server API
```bash
dotnet run
```
Sau khi server khởi chạy thành công, truy cập giao diện **Swagger UI** tại:
`https://localhost:7123/swagger` (hoặc port tương ứng hiển thị trên terminal).

---

## 🚢 Hướng dẫn Triển khai (Deployment Guide)

### 1. Publish ứng dụng ra đĩa
```bash
dotnet publish -c Release -o ./publish
```

### 2. Deploy với Docker Container
Nếu sử dụng Docker, tạo `Dockerfile` tại root `ECommerce_API` và build container:

```bash
# Build Docker Image
docker build -t ecommerce-api:latest .

# Run Container
docker run -d -p 8080:80 --name ecommerce-backend ecommerce-api:latest
```

### 3. Deploy lên Linux (Systemd + Nginx Reverse Proxy)
1. Copy thư mục `./publish` lên server Linux.
2. Cấu hình Service trong `/etc/systemd/system/kestrel-ecommerce.service`.
3. Cấu hình Nginx reverse proxy trỏ về port `5000` của Kestrel service.

---

## 🤝 Tương tác với Monorepo Frontend & Mobile

Dự án Backend này hoạt động như một **RESTful API Standalone Service**, cung cấp Endpoints công khai cho:
- **`ecommerce-client`** (Storefront Web)
- **`crm-admin`** (Admin Dashboard)
- **`E-mobile-app`** (Expo Mobile App)
