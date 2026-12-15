# 2D Sokoban Pixel Art (Unity)

## Mục tiêu
Xây dựng game 2D Sokoban phong cách Pixel Art trên Unity theo hướng tối giản (Zero Manual Assets/Prefabs):
- Toàn bộ sprite 16x16 (`FilterMode.Point`, `PixelsPerUnit = 16`) được sinh tự động bằng code (`Texture2D`) khi `Start()`.
- Logic di chuyển theo lưới `Vector2Int` (1 ô = 1 unit), không dùng `Rigidbody2D` hay `Collider2D`.
- Có 3 màn chơi độ khó tăng dần, nút bấm `S` mở cửa `D`, hỗ trợ `R` (Reset) và `Z` (Undo).

## Tiến trình đã làm
- **Đã tạo `Assets/Scripts/GameManager.cs`:**
  - Sinh sprite 16x16 cho Wall (`#`), Floor (`.`), Box (`B`), Switch (`S`), Door (`D` - đỏ khi đóng, xanh lá khi mở), Player (`P`).
  - Cài đặt 3 màn chơi dạng `string[]`, xử lý đẩy thùng, kiểm tra điều kiện mở cửa, chuyển màn, Reset (`R`) và Undo (`Z`) bằng `Stack`.
  - Tự động cấu hình `Camera.main` sang `Orthographic`, màu nền `#1E1E1E` và căn giữa màn chơi.
- **Đã tạo `Assets/Scripts/PlayerController.cs`:**
  - Nhận input `WASD` / phím mũi tên (`GetKeyDown`), `R`, `Z` và gọi `GameManager`.

## Việc cần làm tiếp theo
1. Mở Unity Editor và nhấn **Play** để chơi ngay (`GameManager` tự động khởi tạo khi chạy nếu chưa có trong Scene).
