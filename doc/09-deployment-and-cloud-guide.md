# Hướng dẫn gắn Database (Neon) & Deploy Web App chi phí tối ưu

Tài liệu này hướng dẫn từng bước đưa hệ thống **Backend ASP.NET Core Web API + PostgreSQL** lên mạng để mọi người (và Frontend Web trên Vercel) có thể truy cập và sử dụng chung với **chi phí thấp nhất ($0/tháng cho đồ án/demo)**.

---

## 1. So sánh nền tảng & Chọn Stack chi phí tối ưu

### 1.1. Bảng so sánh theo từng thành phần

| Thành phần | Lựa chọn đề xuất ($0/tháng) | Lựa chọn thay thế tốt | Ghi chú chi phí & giới hạn |
|---|---|---|---|
| **Database (PostgreSQL)** | **Neon (Free Tier)** | Supabase (Free 500 MB), Azure Database for PostgreSQL (Azure for Students) | **Neon** cực hợp với ASP.NET Core/EF Core: 0.5 GB storage miễn phí, SSL mặc định, tự ngủ khi không dùng để tiết kiệm compute, hỗ trợ **Database Branching** (tách branch `main` và `dev`/`test` như Git). |
| **Backend (ASP.NET Core)** | **Render (Free Web Service — Docker)** | **Azure App Service (Azure for Students)**, Railway ($5 trial), AWS ECS/EC2 | **Render Free ($0/tháng):** chạy thẳng `Dockerfile`, tự động HTTPS, deploy tự động khi push GitHub; lưu ý gói Free sẽ ngủ sau 15 phút không có request (cold-start ~30–50 giây ở request đầu tiên).<br>**Azure for Students:** sinh viên có email `.edu` được tặng **$100 credit/năm miễn phí không cần thẻ tín dụng** — đủ chạy Azure App Service B1 mượt mà **không cold-start** suốt học kỳ. |
| **Frontend Web** *(tách riêng)* | **Vercel (Free Hobby)** | Cloudflare Pages (Free), Netlify (Free) | **Vercel** deploy React/Next.js/Vue trực tiếp từ GitHub, HTTPS & CDN toàn cầu miễn phí, hỗ trợ biến môi trường `VITE_API_BASE_URL` / `NEXT_PUBLIC_API_URL`. |
| **File Storage** *(GĐ 2)* | **Cloudflare R2 (Free)** | Supabase Storage (1 GB), Azure Blob Storage | R2 miễn phí **10 GB/tháng** và **0 phí băng thông tải xuống (egress)**, tương thích AWS S3 SDK cho .NET. |
| **Domain / DNS** | Subdomain miễn phí (`*.onrender.com`, `*.vercel.app`) | Tên miền riêng + Cloudflare DNS (Free) | Đồ án không cần mua domain; nếu có domain riêng, trỏ qua Cloudflare DNS miễn phí. |

### 1.2. Hai gói kiến trúc triển khai khuyến nghị

- **Gói 1 — $0 hoàn toàn (Không cần thẻ tín dụng, không cần email `.edu`):**
  `Frontend (Vercel Free)` ──▶ `Backend ASP.NET Core (Render Free Docker)` ──▶ `Database (Neon Free PostgreSQL)`
- **Gói 2 — Mượt không cold-start (Dành cho sinh viên có Azure for Students — $100 credit miễn phí):**
  `Frontend (Vercel Free)` ──▶ `Backend ASP.NET Core (Azure App Service Linux B1)` ──▶ `Database (Neon Free PostgreSQL)`

---

## 2. Bước 1: Tạo và gắn cơ sở dữ liệu Neon PostgreSQL

1. Đăng ký tài khoản miễn phí tại [neon.tech](https://neon.tech) (đăng nhập bằng GitHub).
2. Tạo Project mới:
   - **Project name:** `student-internship-db`
   - **Postgres version:** `16` hoặc `17`
   - **Region:** chọn khu vực gần Việt Nam nhất (ví dụ **AWS Asia Pacific — Singapore `ap-southeast-1`**) để giảm độ trễ.
3. Lấy **Connection String** trong màn hình Dashboard (chọn tab **Pooled connection** cho runtime API và **Direct connection** cho EF Core Migration):
   - Dạng URI của Neon:
     `postgresql://<user>:<password>@ep-xxx-pooler.ap-southeast-1.aws.neon.tech/neondb?sslmode=require`
   - Chuyển sang dạng chuẩn **Npgsql (.NET)** để đưa vào cấu hình:
     ```text
     Host=ep-xxx-pooler.ap-southeast-1.aws.neon.tech;Port=5432;Database=neondb;Username=<user>;Password=<password>;SSL Mode=Require;Trust Server Certificate=true
     ```
4. **Cấu hình ở máy local bằng User Secrets (tuyệt đối không commit vào `appsettings.json`):**
   ```powershell
   dotnet user-secrets init --project src/StudentSystem.Api
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=ep-xxx.ap-southeast-1.aws.neon.tech;Port=5432;Database=neondb;Username=...;Password=...;SSL Mode=Require" --project src/StudentSystem.Api
   dotnet user-secrets set "Jwt:SecretKey" "chuoi-bi-mat-toi-thieu-32-ky-tu-ngau-nhien" --project src/StudentSystem.Api
   ```
5. **Tạo và chạy EF Core Migration lên Neon:**
   ```powershell
   dotnet ef migrations add InitialCreate --project src/StudentSystem.Infrastructure --startup-project src/StudentSystem.Api
   dotnet ef database update --project src/StudentSystem.Infrastructure --startup-project src/StudentSystem.Api
   ```
   > **Mẹo dùng Neon Branching:** Tạo thêm branch `dev` từ `main` trên Neon. Local dùng connection string của branch `dev` để thoải mái test/reset dữ liệu; bản deploy public dùng branch `main` sạch sẽ.

---

## 3. Bước 2: Đóng gói Backend ASP.NET Core bằng Multi-stage Dockerfile

Đặt file `Dockerfile` ở thư mục gốc của repository để deploy được trên **Render, Azure App Service, Railway, Fly.io hoặc bất kỳ VPS nào**:

```dockerfile
# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj trước để tận dụng Docker layer cache khi restore
COPY src/StudentSystem.Domain/StudentSystem.Domain.csproj src/StudentSystem.Domain/
COPY src/StudentSystem.Application/StudentSystem.Application.csproj src/StudentSystem.Application/
COPY src/StudentSystem.Infrastructure/StudentSystem.Infrastructure.csproj src/StudentSystem.Infrastructure/
COPY src/StudentSystem.Api/StudentSystem.Api.csproj src/StudentSystem.Api/
RUN dotnet restore src/StudentSystem.Api/StudentSystem.Api.csproj

# Copy toàn bộ source và publish
COPY src/ src/
RUN dotnet publish src/StudentSystem.Api/StudentSystem.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime image nhẹ & bảo mật (chạy bằng non-root user)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Render/Cloud thường inject biến PORT; mặc định lắng nghe cổng 8080
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "StudentSystem.Api.dll"]
```

*(Nếu solution tạm thời dùng .NET 9 trước khi nâng lên .NET 10, đổi tag `10.0` thành `9.0` trong `Dockerfile`.)*

---

## 4. Bước 3: Deploy Backend lên Render (Miễn phí $0/tháng)

1. Đẩy mã nguồn (kèm `Dockerfile`) lên GitHub.
2. Đăng nhập [render.com](https://render.com) bằng GitHub → chọn **New +** → **Web Service**.
3. Kết nối repository `Student-Internship-Management-System`:
   - **Runtime:** `Docker`
   - **Region:** `Singapore` (cùng khu vực với Neon DB để giảm độ trễ mạng!)
   - **Instance Type:** `Free`
   - **Health Check Path:** `/health`
4. Vào mục **Environment Variables** và thêm các biến sau (ASP.NET Core dùng dấu `__` thay cho `:`):
   - `ASPNETCORE_ENVIRONMENT` = `Production`
   - `ConnectionStrings__DefaultConnection` = `<Npgsql Connection String của Neon branch main>`
   - `Jwt__Issuer` = `StudentInternshipApi`
   - `Jwt__Audience` = `StudentInternshipWeb`
   - `Jwt__SecretKey` = `<chuỗi ngẫu nhiên tối thiểu 32 ký tự>`
   - `Jwt__AccessTokenMinutes` = `30`
   - `Jwt__RefreshTokenDays` = `7`
   - `Cors__AllowedOrigins__0` = `http://localhost:5173`
   - `Cors__AllowedOrigins__1` = `https://<ten-app-frontend>.vercel.app`
   - `EnableSwaggerInProduction` = `true` *(bật khi còn trong giai đoạn đồ án/demo để Frontend & giảng viên dễ test API)*
5. Bấm **Create Web Service**. Sau khi build xong, Render cấp URL công khai dạng:
   `https://student-internship-api.onrender.com`
6. Kiểm tra sống bằng trình duyệt:
   - `https://student-internship-api.onrender.com/health` → trả `Healthy`
   - `https://student-internship-api.onrender.com/swagger` (hoặc `/scalar/v1`) → mở tài liệu API tương tác.

### Phương án thay thế: Deploy lên Azure App Service (Azure for Students)
1. Kích hoạt gói **Azure for Students** bằng email trường (nhận $100 credit miễn phí).
2. Tạo **App Service (Linux, .NET 10 hoặc Docker Container)** tại region `Southeast Asia` (Singapore).
3. Khai báo cùng bộ Environment Variables như trên trong mục **Configuration → Application settings**.
4. Thiết lập **GitHub Actions** dùng Azure Publish Profile hoặc OIDC để tự động `dotnet publish` và deploy mỗi khi merge vào `main`.

---

## 5. Bước 4: Nối Frontend Web (Vercel) & Bàn giao cho nhóm

Phần Frontend được làm riêng (React / Next.js / Vue) và deploy lên **Vercel** (`$0/tháng`):

1. **Thông tin Backend cần bàn giao cho người làm Frontend:**
   - **API Base URL (Production/Demo):** `https://student-internship-api.onrender.com/api/v1`
   - **Tài liệu OpenAPI / Swagger UI:** `https://student-internship-api.onrender.com/swagger` (kèm file `/openapi/v1.json` để sinh TypeScript types tự động).
   - **Tài khoản demo đã seed sẵn** (Email + Password mẫu cho 3 vai trò `Student`, `InternshipCoordinator`, `SystemAdministrator`).
   - **Format lỗi chuẩn (`ApiErrorResponse`)** và luồng tự động gọi `/api/v1/auth/refresh` khi gặp `401`.
2. **Đồng bộ CORS sau khi Frontend lên Vercel:**
   - Khi Frontend deploy xong và có domain chính thức (ví dụ `https://sims-web.vercel.app`), cập nhật biến `Cors__AllowedOrigins__1` trên Render/Azure thành đúng domain đó và restart service.
   - Kiểm tra trình duyệt (DevTools → Network) không còn lỗi CORS và request `Authorization: Bearer <token>` hoạt động trơn tru.

---

## 6. Checklist kiểm tra trước khi chấm điểm / chia sẻ public

- [ ] `GET /health` trả về `200 OK` và xác nhận kết nối thành công tới Neon PostgreSQL.
- [ ] Không có bất kỳ password, JWT Secret hay Connection String thật nào nằm trong lịch sử Git.
- [ ] Database trên Neon đã chạy đủ Migrations và seed sẵn dữ liệu demo tối thiểu (3 tài khoản theo 3 vai trò, 1 kỳ thực tập đang `Open`, 2–3 vị trí `Published`).
- [ ] Kiểm tra trực tiếp luồng E2E trên môi trường deploy: Đăng nhập → Tạo nháp → Nộp hồ sơ → Cán bộ duyệt → Sinh viên xác nhận → Ghi nhật ký → Chấm điểm → Chốt hoàn tất → Xem AuditLog.
- [ ] CORS chỉ mở đúng origin của Frontend (localhost dev + domain Vercel).
