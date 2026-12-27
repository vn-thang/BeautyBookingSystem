# BeautyBookingSystem

BeautyBookingSystem là nền tảng đặt lịch và quản lý hoạt động kinh doanh dịch vụ làm đẹp. Dự án gồm ứng dụng Flutter cho khách hàng, ứng dụng Flutter cho cửa hàng, cổng quản trị web và backend API dùng chung.

## Tính năng

### Ứng dụng khách hàng

- Tìm kiếm cửa hàng và dịch vụ, xem thông tin chi tiết, lưu mục yêu thích.
- Đặt lịch theo dịch vụ, nhân viên và khung giờ; theo dõi, đổi hoặc hủy lịch theo chính sách.
- Thanh toán, đánh giá dịch vụ, nhận thông báo và quản lý hồ sơ cá nhân.

### Ứng dụng cửa hàng

- Quản lý thông tin cửa hàng, dịch vụ, nhân viên, lịch làm việc và ngày nghỉ.
- Theo dõi và điều phối lịch hẹn: phân công nhân viên, cập nhật trạng thái, tạo lịch tại cửa hàng.
- Theo dõi khách hàng, đánh giá và doanh thu; quản lý giao dịch ví và yêu cầu rút tiền.

### Cổng quản trị

- Theo dõi tình hình hoạt động trên dashboard; quản lý người dùng, cửa hàng, lịch hẹn và đánh giá.
- Quản lý giao dịch, yêu cầu rút tiền và các nghiệp vụ tài chính của nền tảng.
- Theo dõi thông báo và quản lý cấu hình, chính sách, nội dung hệ thống.

### Backend

- Cung cấp API dùng chung, phân quyền theo vai trò và xử lý các nghiệp vụ đặt lịch, thanh toán, ví.
- Chạy tác vụ nền định kỳ như xử lý booking quá hạn, phí dịch vụ và gửi lại thông báo khi cần.

## Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Backend | C#, ASP.NET Core 9, Entity Framework Core |
| Cơ sở dữ liệu | PostgreSQL 17 |
| Web Admin | React 19, Vite, Ant Design |
| Ứng dụng di động | Flutter, Dart |
| CI/CD và container | GitHub Actions, Docker, Docker Compose |

## Cấu trúc dự án

```text
src/
├── Backend_API/       # Backend API và các dự án .NET
├── Mobile_Customer/   # Ứng dụng khách hàng
├── Mobile_Store/      # Ứng dụng cửa hàng
└── Web_Admin/         # Cổng quản trị
compose.yaml           # Chạy API và PostgreSQL bằng Docker Compose
```

## Bắt đầu

### Yêu cầu

- Docker Desktop
- .NET SDK 9, Node.js 22 hoặc Flutter stable tùy ứng dụng muốn chạy riêng

### Chạy backend

Tạo cấu hình local từ file mẫu và thay các giá trị cần thiết:

```powershell
Copy-Item .env.example .env
```

Khởi động API và PostgreSQL:

```bash
docker compose up --build -d
```

API chạy tại `http://localhost:5294`; Swagger tại `http://localhost:5294/swagger`.

### Chạy Web Admin

```bash
cd src/Web_Admin
npm ci
npm run dev
```

Web Admin mặc định chạy tại `http://localhost:5173`. Cấu hình `VITE_API_BASE_URL` trong file `.env` nếu API chạy ở địa chỉ khác.

### Chạy ứng dụng Flutter

Chọn `src/Mobile_Customer` hoặc `src/Mobile_Store`, sau đó:

```bash
flutter pub get
flutter run
```

Đây là địa chỉ API mà ứng dụng Flutter sẽ gọi; truyền địa chỉ phù hợp với thiết bị chạy app bằng `--dart-define=API_BASE_URL=<url>`:

- Windows/macOS: `http://localhost:5294`
- Android Emulator: `http://10.0.2.2:5294`
- Thiết bị thật: địa chỉ IP LAN của máy đang chạy API

## Tích hợp

Hệ thống có thể tích hợp VNPay, Firebase, Cloudinary, email và Gemini. Các dịch vụ này cần cấu hình credentials riêng; xem [appsettings.example.json](src/Backend_API/BeautyBookingSystem.API/appsettings.example.json) để biết các nhóm cấu hình.

## Kiểm thử và CI

Backend có unit test và một số kiểm thử tích hợp PostgreSQL. GitHub Actions chạy kiểm tra backend, Web Admin, ứng dụng Flutter và Docker image.

```bash
dotnet build src/Backend_API/BeautyBookingSystem.sln --configuration Release
dotnet test src/Backend_API/BeautyBookingSystem.Tests/BeautyBookingSystem.Tests.csproj
```

## Triển khai và dữ liệu

API, Web Admin và hai ứng dụng Flutter được triển khai riêng theo môi trường. Cấu hình production và credentials cần đặt trong secret manager của nền tảng, không lưu trong source hoặc commit lên Git.

API hỗ trợ migration và seed khi khởi động. Với database đã có dữ liệu, cần sao lưu và xác minh schema trước khi migration; backup/PITR phụ thuộc nhà cung cấp database. Không chạy migration hoặc baseline trên production nếu chưa có bản sao lưu có thể khôi phục.
