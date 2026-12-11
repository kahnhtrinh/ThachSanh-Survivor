# Thạch Sanh: Đêm Săn Chằn

Game hành động sống sót (survivor-like) trên điện thoại, lấy cảm hứng từ truyện cổ tích Thạch Sanh.
Người chơi điều khiển Thạch Sanh chống lại từng đợt yêu quái, chọn phép nâng cấp sau mỗi lần lên cấp,
tiến hoá vũ khí và hạ boss cuối màn.

> Làm bằng **Unity 6.3 LTS (C#)**, chạy trên **Android**, màn hình dọc.

**🎬 Video demo:** https://youtu.be/B82wr74YAZU

**📱 Tải game (APK cho Android):** xem mục [Releases](https://github.com/kahnhtrinh/ThachSanh-Survivor/releases). Tải file `.apk` về điện thoại, mở ra và cho phép *Cài ứng dụng không rõ nguồn*.

## Tính năng chính

- **2 màn chơi, map vẽ tay:** Rừng Đa Cổ Thụ (boss Chằn Tinh) và Hang Đại Bàng (boss Đại Bàng Tinh).
  Có vực sâu, cầu, cây và đá chặn đường. Cây và đá mờ đi khi nhân vật đi ra phía sau.
- **Nâng cấp trong trận:** chọn 1 trong 3 phép mỗi lần lên cấp, ghép vũ khí với phép phụ để tiến hoá.
- **Boss có nhiều kiểu đòn:** lao tới, phun độc, mưa độc, gọi quân, bổ nhào, lốc xoáy. Nổi điên khi còn nửa máu.
- **Phân cảnh:** mở màn, boss xuất hiện, hạ boss, chiêu cuối có chân dung nhân vật.
- **Nâng cấp lâu dài (Lò Rèn):** dùng vàng mang về sau mỗi trận để mạnh lên vĩnh viễn.
- **Hệ thống hằng ngày:** quà đăng nhập 7 ngày, 3 nhiệm vụ ngày, chấm đỏ báo khi có quà.
- **Trải nghiệm điện thoại:** cần điều khiển ảo, bản đồ nhỏ, vuốt để đổi màn, nút kích hoạt khi nhả tay, rung phản hồi, cài đặt âm thanh và rung.

## Cách chơi

| Thao tác | Điện thoại | Máy tính |
|---|---|---|
| Di chuyển | Kéo ngón tay ở bất kỳ đâu | Kéo chuột / WASD |
| Lướt (Dash) | Nút tròn bên phải | Space |
| Gọi Sấm (chiêu cuối) | Nút tròn dưới cùng | Q |
| Xem mô tả phép | Giữ vào ô phép | Giữ chuột |

## Cấu trúc thư mục

```
Assets/
├── _ThachSanh/              Toàn bộ nội dung tự làm của game
│   ├── Scenes/              ThachSanh.unity (scene duy nhất)
│   ├── Scripts/
│   │   ├── Core/            Vòng lặp game, màn chơi, phép, rơi đồ, phân cảnh
│   │   ├── Boss/            Trí khôn và các đòn của boss
│   │   ├── UI/              Sảnh chờ, HUD, thẻ nâng cấp, bảng nhiệm vụ
│   │   ├── Progression/     Lò Rèn (Meta) và hệ thống hằng ngày (Daily)
│   │   ├── Map/             Vật cản, cầu, tán cây mờ, lửa trại
│   │   ├── Visuals/         Hình vẽ bằng code (PixelArt) và hiệu ứng hạt (Fx)
│   │   └── Audio/           Âm thanh tạo bằng code
│   └── Maps/
│       ├── RungDa/Generated/       Tile và ảnh do công cụ dựng map sinh ra
│       └── HangDaiBang/
│           ├── Generated/          Tile của map hang
│           └── Pieces/             Mảnh ghép map hang (không đưa lên git, xem phần bản quyền)
├── ThirdParty/              Gói asset của tác giả khác, giữ nguyên gốc
└── Settings/                Cài đặt URP, Input System (Unity tạo sẵn)
```

**Quy ước:**
- `_ThachSanh/` có dấu gạch dưới để luôn nằm trên cùng, tách rõ đồ tự làm với đồ tải về.
- Asset bên thứ ba chỉ nằm trong `ThirdParty/`, không sửa trực tiếp.
- Lớp `SanChanGame` là `partial class`, chia ra nhiều file theo chức năng (UI, Boss, Loot...) để mỗi file ngắn và dễ đọc.

## Mở project

1. Cài **Unity 6000.3** (Unity 6.3 LTS) có module **Android Build Support**.
2. Mở thư mục project bằng Unity Hub, mở scene `Assets/_ThachSanh/Scenes/ThachSanh.unity`.
3. Các gói asset trong `ThirdParty/` (trừ Kenney) không có trên git vì bản quyền. Hãy tải từ trang tác giả (phần dưới) và đặt vào đúng thư mục.

## Ghi công (Credits)

- **Kenney** — RPG Expansion (khung nút, bảng UI). Giấy phép CC0.
- **Szadi art** — tileset hang động.
- **judgemon21** — Forest Ground Lite 32px (đất, cỏ, bụi cây).
- **mutterpixel (Pocket Cozy Pixels)** — Forest Trees Pack 32x32.

Asset của Szadi art, judgemon21 và mutterpixel chỉ được dùng trong game, **không được chia sẻ lại**,
nên không có trong kho git. Giấy phép của judgemon21 cấm dùng asset để huấn luyện AI.

## Về cách làm

Game làm trong khoảng 1 tuần. Mình có dùng trợ lý AI để hỗ trợ viết code. Phần thiết kế game, cảm giác chơi,
dựng và chỉnh map, test trên điện thoại thật và quyết định cuối cùng do mình thực hiện.
