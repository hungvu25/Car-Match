# Thay hình tàu trong Unity

Dừng Play, chọn **Board → Board View → Fleet Sprites**. Kéo sprite vào từng ô rồi lưu scene bằng Ctrl+S. Ô để trống sẽ dùng sprite Star Sparrow có sẵn trên máy hoặc hình tạm nếu thiếu sprite. Dùng PNG nền trong suốt, import dạng Sprite (2D and UI), mũi tàu hướng lên. Game giữ tỉ lệ và màu gốc của hình.

| Nhóm dữ liệu | Ô Inspector | Dáng tạm |
|---|---|---|
| Red | Red Rocket | Tên lửa |
| Blue | Blue Saucer | Đĩa bay |
| Green | Green Twin | Hai thân |
| Yellow | Yellow Delta | Cánh tam giác |
| Purple | Purple Diamond | Hình thoi |
| Tunnels | Landing Pad | Bãi đáp tròn |
| Hidden | Hatch | Nắp khoang |

Không vẽ số hoặc dấu hỏi lên sprite. Game tự đặt ký hiệu ở giữa. Bãi đáp chiếm ô Cell, tàu đậu tại Spawn Cell bên cạnh. Số trên vòng tròn chỉ tính Queued Cars chưa lấy ra. Khoang mở theo đường ra của tàu đã đặt trong Cars và chỉ mở một lần mỗi ván.

## Thêm màn

Nhân bản một Level Data, đổi tên asset và Title, chỉnh vị trí cùng loại tàu. Kéo asset mới vào cuối **Board → Board View → Levels**, lưu scene. Thứ tự danh sách quyết định thứ tự chơi. Nội dung hướng dẫn chung hiển thị trong BoardView để giữ nguyên các asset cũ. Tên năm asset gốc có tiêu đề hiển thị riêng, các asset mới dùng Title.

## Star Sparrow Modular Spaceship 6.0 của Ebal Studios

Bản trên máy dùng ảnh nhìn từ trên xuống của các mẫu 16 (đỏ), 21 (xanh dương), 17 (xanh lá), 9 (vàng) và 40 (tím). Sprite trong Inspector luôn được ưu tiên. Bãi đáp và khoang giữ nguyên.

Mã nguồn công khai vẫn chạy với các hình tạm. Để dựng lại bộ tàu, nhập gói từ My Assets của bạn vào Assets/StarSparrow, gồm cả Legacy/Standard/Textures. Dừng Play rồi chọn **Car Match → Bake Star Sparrow sprites** trong Unity. Công cụ ghi lại 5 PNG tại Assets/CarMatch/Resources/StarSparrow. Gói và PNG được loại khỏi Git. Chọn **Car Match → Preview Star Sparrow models** để xem 40 mẫu trong Library/FleetPreview.png theo thứ tự từ trái qua phải, từ trên xuống.

## Góc nhìn 2.5D

Camera nghiêng phối cảnh, tàu là mô hình 3D Star Sparrow nổi trên bàn và có bóng; luật chơi vẫn tính trên lưới 2D. Sau khi nhập gói, dừng Play rồi chọn **Car Match → Use Star Sparrow 3D models**: công cụ gán 5 thân tàu, 5 texture và shader `CarMatch/Fleet3D` vào **Board → Board View → Fleet Models** rồi lưu scene. Ô thân tàu để trống sẽ dùng sprite như cũ, khoang đóng và bãi đáp vẫn là hình phẳng.

Trong mục **2.5D view** của Board View: bỏ chọn Perspective View để quay về góc nhìn 2D, chỉnh Tilt Angle (độ nghiêng), Field Of View và Hover Height (độ cao tàu). Nếu tàu bay ngược đầu, chọn Nose Along Negative Z trong Fleet Models.
