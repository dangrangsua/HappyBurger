# THEME 2 HANDOFF — BÃI BIỂN (`Theme2_Beach`)

Tài liệu bàn giao cho đoạn chat mới để chuẩn bị **Asset 3D / Icon 2D / Map Bãi Biển** và lắp ráp scene `Assets/Scenes/Theme2_Beach.unity`.

> **Lưu ý quy tắc workspace (`AGENTS.md`)**: Mặc định chỉ đọc & tư vấn; chỉ sửa/tạo file khi người dùng yêu cầu trực tiếp và luôn sao lưu bằng skill `safe-rollback` vào `D:\RollBackHPBG` trước khi chỉnh sửa.

---

## 1. Thông tin Project & Môi trường
- **Workspace**: `d:\Unity\HappyBurger`
- **Unity Version**: `6000.3.6f1` (URP `17.3.0`, AI Navigation `2.0.9`, FMOD Studio, Input System `Both`)
- **Theme 1 (đã hoàn chỉnh)**: `Assets/Scenes/SampleScene.unity` (Nhà Hàng Burger Cổ Điển — 10 Level, 70 bước, 210 sao)
- **Scene đích của Theme 2**: `Assets/Scenes/Theme2_Beach.unity` *(cần tạo mới và thêm vào `File -> Build Settings / Build Profiles -> Scene List`)*
- **Tên Scene bắt buộc khớp `ThemeManager`**: **`Theme2_Beach`**

---

## 2. Hạ tầng Code ĐÃ SẴN SÀNG 100% (Không cần viết lại)

Toàn bộ script gameplay đã được nâng cấp đa-Theme & đa-món ăn (tương thích 100% Theme 1 và sẵn sàng cho Theme 2 & 3):

| Script | Vai trò trong Theme 2 (Bãi Biển) |
|---|---|
| `Assets/Scripts/Mananger/FoodItem.cs` | Đã có sẵn `FoodType.BBQ`, `FoodType.IceCream`, `FoodType.Mocktail` + `stackHeightOverride` & `baseYOffsetOverride` để chỉnh khoảng cách xếp chồng cho từng model đồ ăn |
| `Assets/Scripts/Player/PlayerStacking.cs` | Tự nhận diện `FoodType` và tự nâng khoảng cách xếp chồng cho món cao (`IceCream`, `Mocktail`) |
| `Assets/Scripts/Mananger/MachineStation.cs` | Tự đồng bộ `foodType` theo component `FoodItem` gắn trên Prefab đồ ăn |
| `Assets/Scripts/Mananger/DiningTable.cs` | Có `acceptedFood` + `additionalAcceptedFoods[]` (bàn khu chính set `acceptedFood = BBQ`, `additionalAcceptedFoods = [IceCream]`; bàn Bar set `acceptedFood = Mocktail`) |
| `Assets/Scripts/Mananger/TableManager.cs` | Có `GetTableForFood(FoodType)` & `GetAllTables()` (tự quét tất cả bàn trong scene nếu cần) |
| `Assets/Scripts/AI/CustomerAI.cs` | Có `useCustomFoodType = true`, `possibleFoodTypes[]` (tự chỉ chọn món của máy **đã xây**, không bao giờ đòi Kem trước khi xây Máy Kem!), và `foodVisuals[]` (đổi icon + màu bong bóng theo món) |
| `Assets/Scripts/Mananger/TakeAwayStation.cs` | Có `primaryFoodType` & `secondaryFoodType` (set `BBQ` + `IceCream` hoặc `Mocktail`) |
| `Assets/Scripts/AI/TakeAwayCustomer.cs` | Có `extraFoodVisuals[]` (đổi icon + màu bong bóng cho `BBQ`, `IceCream`, `Mocktail`) |
| `Assets/Scripts/AI/StaffAI.cs` | Bot đa năng tự quét mọi `MachineStation`, `DiningTable`, `TakeAwayStation` đang mở trong scene (không cần sửa code cho Theme 2) |
| `Assets/Scripts/Mananger/SaveManager.cs` | Tự lưu riêng theo tên scene: `happyburger_save_Theme2_Beach.json` (không đè save của Theme 1) |
| `Assets/Scripts/Mananger/ProgressionManager.cs` | Đã cài sẵn toàn bộ **10 Level / 68 bước** của Theme 2 (`BuildTheme2Steps()`). Chỉ cần set `themeIndex = 2` trong Inspector |
| `Assets/Scripts/Mananger/ThemeManager.cs` | Tự tạo nút **CHI NHÁNH** trên `UICanvas`, bảng chọn Theme 1/2/3, popup chúc mừng khi xong Lv10, và công tắc `unlockAllThemesForTesting` trên `ProgressionManager` |
| `Assets/Scripts/Mananger/BuildingUpgrade.cs` | Hỗ trợ Lv0 (chưa xây) → Lv1/Lv2/Lv3 + tự bật/tắt `NavMeshObstacle` khi xây xong Lv1 |
| `Assets/Scripts/Mananger/PassiveIncomeZone.cs` | Gắn thẳng lên **Quầy cho thuê Ván lướt sóng** (tương tự Nhà vệ sinh ở Theme 1) |

---

## 3. Danh sách Asset cần tìm / tạo cho Theme 2 (Bãi Biển)

> **Mẹo kiểm tra trước khi tải mới**: Kiểm tra xem các pack đã có trong `Assets/Import/` (`Food Pack - Low Poly Assets`, `TP_FastFood`, `KennyNatureKit`, `Furniture Mega Pack`, `Cute_Furniture_Free`, `Stylized Low Poly Coffee Shop Props Pack`) đã có sẵn món ăn (BBQ, Kem, Cocktail), cây cọ, ghế/bàn gỗ nào dùng lại được chưa.

### A. Asset Môi trường Map Bãi Biển (Low-Poly / Stylized Toon sáng ấm)
Nên làm script Editor tương tự `Assets/Scripts/Editor/HappyBurgerMapBuilder.cs` (ví dụ `BeachMapBuilder.cs`) hoặc xếp trực tiếp trong nhóm `--- ENVIRONMENT ---`:
1. **Mặt sàn & Địa hình**:
   - Nền cát vàng (khu chính bãi biển) + sàn gỗ sàn bar / cầu tàu (`Wooden Deck / Boardwalk`) cho khu bếp & quầy Bar.
   - Mặt nước biển xanh ngọc ở 1 hoặc 2 cạnh map (có dải bọt sóng ven bờ).
   - Lối đi lát gỗ từ cổng vào cho khách đi bộ (Theme 2 **không có Drive-Thru**).
2. **Trang trí ngoại cảnh**:
   - Cây dừa / cây cọ (`Palm Tree`), đá biển, bụi cỏ nhiệt đới, hàng rao tre/gỗ, đèn lồng dây, phao cứu sinh, ván lướt sóng cắm trên cát, mái lợp lá tranh (`Tiki Roof`) cho quầy Bar & Quầy Thanh Toán.
3. **Ánh sáng (Lighting)**:
   - Directional Light nắng vàng biển ấm + Ambient Trilight (trời xanh nhạt `#BFE8FF`, chân trời vàng cát `#FFE5B4`, mặt đất cát `#E6C38E`).

### B. 3 Prefab Đồ ăn 3D + 3 Icon 2D (Sprite PNG)
Mỗi Prefab đồ ăn lưu tại `Assets/Prefabs/Food/` (hoặc thư mục tương tự), **bắt buộc gắn script `FoodItem`**:

| Prefab 3D | `FoodItem.foodType` | Gợi ý `stackHeightOverride` / `baseYOffsetOverride` | Icon 2D (Texture Type = `Sprite (2D and UI)`) |
|---|---|---|---|
| `BBQ.prefab` (Xiên nướng / Đĩa BBQ) | `FoodType.BBQ` | `0.18` / `0` (hoặc chỉnh theo chiều cao model) | `Assets/Art/bbq.png` |
| `IceCream.prefab` (Ly/Ốc quế Kem) | `FoodType.IceCream` | `0.50` / `0.25` (nếu pivot giữa thân) | `Assets/Art/icecream.png` |
| `Mocktail.prefab` (Ly Mocktail dừa/nhiệt đới) | `FoodType.Mocktail` | `0.55` / `0.28` (nếu pivot giữa thân) | `Assets/Art/mocktail.png` |

### C. Model Công trình & Nội thất (Cần 3 cấp `LV1`, `LV2`, `LV3` cho máy và bàn)
Mỗi công trình nâng cấp có 3 GameObject con `LV1`, `LV2`, `LV3` (có thể khác màu/chi tiết trang trí hoặc kích thước/độ sang trọng tăng dần):

| Nhóm | Số lượng | Mô tả ngoại hình đề xuất (Lv1 → Lv3) |
|---|---|---|
| **Quầy Thanh Toán** | 1 | Quầy gỗ/tre mái lá Tiki + máy tính tiền |
| **Phòng Upgrade** | 1 | Bàn gỗ quản lý bãi biển + dù nhỏ |
| **Phòng HR** | 1 | Bàn tuyển dụng nhân viên bãi biển |
| **Máy nướng BBQ** | 2 | Lò nướng than (Lv1) → Lò nướng inox có mái che (Lv2) → Quầy nướng BBQ cỡ lớn có ống khói (Lv3) |
| **Máy làm Kem** | 1 | Xe/tủ kem nhỏ (Lv1) → Quầy kem tươi 2 vòi (Lv2) → Quầy kem nhiệt đới có biển hiệu ốc quế lớn (Lv3) |
| **Máy pha Mocktail** | 1 | Máy xay sinh tố gỗ (Lv1) → Quầy pha chế Tiki (Lv2) → Quầy pha chế đèn neon/trái cây (Lv3) |
| **Ghế Sunbed (Bàn đơn - 1 ghế)** | 3 | Ghế tắm nắng gỗ (Lv1) → Ghế có đệm màu + bàn nhỏ (Lv2) → Ghế resort cao cấp có ô che riêng (Lv3) |
| **Bàn Ô che nắng (Bàn 2 - 2 ghế)** | 4 | Bàn gỗ + dù nhỏ (Lv1) → Bàn dù sọc màu rực rỡ (Lv2) → Bàn chòi lá mini 2 ghế (Lv3) |
| **Bàn tiệc (Bàn 4 - 4 ghế)** | 3 | Bàn picnic gỗ 4 chỗ (Lv1) → Bàn tiệc có khăn trải & dù lớn (Lv2) → Chòi gỗ VIP 4 chỗ có đèn (Lv3) |
| **Bàn Bar (2 ghế khu Bar)** | 7 | Bàn tròn cao + ghế đẩu gỗ (Lv1) → Bàn Bar tre + ghế có đệm (Lv2) → Bàn Bar đèn trang trí nhiệt đới (Lv3) |
| **Quầy Take-Away ven biển** | 1 | Quầy gỗ mở mặt tiền chia 2 khay (Trái: `BBQ`, Phải: `IceCream`) |
| **Quầy cho thuê Ván lướt sóng** | 1 | Giá gỗ đựng 3–5 tấm ván lướt sóng nhiều màu + mái lá (Passive Income) |

### D. 3 Prefab Khách Bãi Biển (nhân bản từ `Khach.prefab` & `KhachTakeAway.prefab`)
Có thể tái sử dụng model nhân vật hiện có (hoặc đổi màu áo/quần sặc sỡ kiểu đi biển) và cấu hình Inspector:
1. **`KhachBeachMain.prefab`** (`CustomerAI`):
   - `useCustomFoodType = true`
   - `primaryFoodType = FoodType.BBQ`
   - `possibleFoodTypes = [ FoodType.BBQ, FoodType.IceCream ]` *(tự động chỉ gọi BBQ ở Lv1; sang Lv2 khi xây xong Máy Kem sẽ gọi ngẫu nhiên BBQ hoặc Kem!)*
   - `foodVisuals`: gắn 2 dòng `(BBQ, bbq.png, màu vàng cam)` và `(IceCream, icecream.png, màu hồng/kem)`
2. **`KhachBeachBar.prefab`** (`CustomerAI`):
   - `useCustomFoodType = true`
   - `primaryFoodType = FoodType.Mocktail`
   - `possibleFoodTypes = [ FoodType.Mocktail ]`
   - `foodVisuals`: gắn `(Mocktail, mocktail.png, màu xanh ngọc)`
3. **`KhachBeachTakeAway.prefab`** (`TakeAwayCustomer`):
   - `extraFoodVisuals`: gắn icon + màu cho `BBQ`, `IceCream` (và `Mocktail` nếu dùng).

---

## 4. Bảng `nodeId` & Giá Tiền Chuẩn (Khớp 100% `ProgressionManager.BuildTheme2Steps()`)

Khi tạo 26 `BuildingUpgrade` trong scene `Theme2_Beach.unity`, **bắt buộc điền đúng từng `nodeId` dưới đây**:

| `nodeId` | Tên công trình | Giá Lv1 | Giá Lv2 | Giá Lv3 | Ghi chú kết nối trên `BuildingUpgrade` |
|---|---|---:|---:|---:|---|
| `quay_thanh_toan` | Quầy Thanh Toán | 200 | — | — | `objectsToEnableWhenBuilt`: `[SpawnBeachMain]` |
| `phong_upgrade` | Phòng Upgrade | 200 | — | — | `objectsToEnableWhenBuilt`: `[UpgradeTriggerZone]` |
| `phong_hr` | Phòng HR | 200 | — | — | `objectsToEnableWhenBuilt`: `[HRTriggerZone]` |
| `take_away` | Quầy Take-Away ven biển | 800 | — | — | `objectsToEnableWhenBuilt`: `[TakeAway_StationZone]` |
| `van_luot_song` | Quầy thuê Ván lướt sóng | 1000 | — | — | `objectsToEnableWhenBuilt`: `[Surfboard_PassiveZone]` (`PassiveIncomeZone`) |
| `may_bbq_1`, `may_bbq_2` | Máy nướng BBQ (#1–#2) | 300 | 450 | 675 | `targetMachineZone` + `objectsToEnableWhenBuilt`: `[May_BBQ_i]` |
| `may_kem_1` | Máy làm Kem | 500 | 750 | 1125 | `targetMachineZone` + `objectsToEnableWhenBuilt`: `[May_Kem]` |
| `may_mocktail_1` | Máy pha Mocktail | 500 | 750 | 1125 | `targetMachineZone` + `objectsToEnableWhenBuilt`: `[May_Mocktail, SpawnBeachBar, Quay_Bar]` |
| `sunbed_1` .. `sunbed_3` | Ghế Sunbed (Bàn đơn ×3) | 50 | 75 | 115 | `targetTable` (`acceptedFood = BBQ`, `additional = [IceCream]`) |
| `ban_o_1` .. `ban_o_4` | Bàn Ô che nắng (Bàn 2 ×4) | 100 | 150 | 225 | `targetTable` (`acceptedFood = BBQ`, `additional = [IceCream]`) |
| `ban_tiec_1` .. `ban_tiec_3` | Bàn tiệc (Bàn 4 ×3) | 200 | 300 | 450 | `targetTable` (`acceptedFood = BBQ`, `additional = [IceCream]`) |
| `ban_bar_1` .. `ban_bar_7` | Bàn Bar (×7) | 100 | 150 | 225 | `targetTable` (`acceptedFood = Mocktail`) |

> **Gợi ý tiền khởi đầu (`MoneyManager.totalMoney`)**: `600` (đủ xây ngay `quay_thanh_toan` $200 + `may_bbq_1` $300 + 2 ghế Sunbed $100 để mở màn mượt như Theme 1).

---

## 5. Checklist lắp ráp Scene `Assets/Scenes/Theme2_Beach.unity`

1. **Tạo khung Scene**:
   - Nhân bản `Assets/Scenes/NoMap.unity` → đổi tên thành `Assets/Scenes/Theme2_Beach.unity`.
   - Giữ lại bộ khung core: `Main Camera`, `Directional Light`, `Player`, `GameManager` (`MoneyManager`, `SettingsManager`, `SaveManager`), `AudioManager`, `EventSystem`, `UICanvas` (có sẵn `FloatingJoystickZone`, `SettingsPanel`, `UpgradePanel`, `HRPanel`, `ProgressionHUD`), `NavMesh_Manager`, `TableManager`, `Upgrade_HR_System`, `Progression_System`.
   - Xóa toàn bộ `DriveThru_System`, tường/bàn/máy/quầy của Theme 1.
2. **Cấu hình Manager**:
   - `ProgressionManager` trên `Progression_System`: đặt **`themeIndex = 2`**.
   - `TableManager`: kéo 10 bàn khu chính (`sunbed_1..3`, `ban_o_1..4`, `ban_tiec_1..3`) vào `burgerTables`, kéo 7 bàn Bar (`ban_bar_1..7`) vào `cafeTables`.
   - `TakeAwayStation`: đặt `primaryFoodType = FoodType.BBQ`, `secondaryFoodType = FoodType.IceCream`, `customerPrefab = KhachBeachTakeAway`.
   - `HRManager`: gán `restPoint` mới trên bãi biển, để trống `driveThruCounter` (Bot tự bỏ qua Drive-Thru khi scene không có!).
   - `CustomerSpawner`:
     - `SpawnBeachMain` → `customerPrefab = KhachBeachMain`, `targetQueue = BeachMainQueue`.
     - `SpawnBeachBar` → `customerPrefab = KhachBeachBar`, `targetQueue = BeachBarQueue` (ẩn lúc đầu, bật khi xây `may_mocktail_1`).
3. **NavMesh động (đúng chuẩn Theme 1)**:
   - Gắn `NavMeshModifier` (`Ignore From Build = true`, `Apply To Children = true`) + `NavMeshObstacle` (`Carve = true`) lên tất cả bàn, máy, quầy, `UpgradeTable`, `HrTable`, `SurfboardRental`.
   - Chọn `NavMesh_Manager` → bấm **Bake** 1 lần duy nhất lên mặt sàn cát & sàn gỗ.
4. **Build Settings & Test chuyển Map**:
   - Mở `File -> Build Profiles / Build Settings` → kéo cả `Assets/Scenes/SampleScene.unity` và `Assets/Scenes/Theme2_Beach.unity` vào **Scene List**.
   - Để test chuyển sang Theme 2 ngay lập tức từ Theme 1: tick **`unlockAllThemesForTesting`** trên `Progression_System` → bấm Play → bấm nút **CHI NHÁNH** ở góc dưới-phải màn hình → chọn **Theme 2: Bãi Biển**.
