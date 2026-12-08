---
name: safe-rollback
description: >-
  Backs up project files to D:\RollBackHPBG before any authorized edit, creation,
  or deletion in the HappyBurger workspace, and restores them on rollback
  requests. Use whenever the user explicitly instructs the agent to modify,
  create, or delete project files, or asks to rollback/undo previous changes.
---

# Safe Rollback (`D:\RollBackHPBG`)

Quy trình sao lưu và hoàn tác an toàn cho project `d:\Unity\HappyBurger`, lưu bản backup ngoài thư mục Unity tại `D:\RollBackHPBG`.

## 1. Trước khi sửa / tạo / xóa file (Bắt buộc)

Chỉ thực hiện khi người dùng đã yêu cầu trực tiếp việc chỉnh sửa project.

1. Tạo một thư mục snapshot mới theo thời gian và mô tả ngắn (không dấu, gạch nối):
   `D:\RollBackHPBG\yyyyMMdd_HHmmss_<short-tag>`
2. Với **mỗi file sắp sửa hoặc sắp xóa**:
   - Sao lưu bản gốc vào thư mục snapshot, **giữ nguyên cấu trúc đường dẫn tương đối** so với `d:\Unity\HappyBurger` (ví dụ: `D:\RollBackHPBG\20261124_170000_fix-ui\Assets\Scripts\UI.cs`).
   - Nếu là xóa/đổi tên file trong Unity, sao lưu thêm file `.meta` tương ứng (nếu tồn tại).
3. Ghi lại danh sách thao tác vào `manifest.json` trong thư mục snapshot:
   ```json
   {
     "createdAt": "2026-11-24T17:00:00+07:00",
     "note": "Mô tả ngắn đợt sửa",
     "workspace": "d:\\Unity\\HappyBurger",
     "modified": ["Assets\\Scripts\\Example.cs"],
     "created": ["Assets\\Scripts\\NewHelper.cs"]
   }
   ```
   - `modified`: các file đã tồn tại và sắp bị sửa hoặc xóa (đều phải có bản sao trong snapshot).
   - `created`: các file mới sắp được tạo (chưa có trước đó).
4. Chỉ tiến hành sửa/tạo/xóa file trong project **sau khi** bước backup hoàn tất.

> **Lệnh PowerShell mẫu để backup nhanh 1 file:**
> ```powershell
> $ws = "d:\Unity\HappyBurger"
> $snap = "D:\RollBackHPBG\<yyyyMMdd_HHmmss_tag>"
> $rel = "Assets\Scripts\Example.cs"
> $dst = Join-Path $snap $rel
> New-Item -ItemType Directory -Force -Path (Split-Path $dst) | Out-Null
> Copy-Item -LiteralPath (Join-Path $ws $rel) -Destination $dst -Force
> ```

## 2. Khi người dùng yêu cầu Rollback / Hoàn tác

1. Tìm snapshot mới nhất trong `D:\RollBackHPBG` (hoặc hỏi/liệt kê nếu người dùng muốn hoàn tác về một mốc cũ hơn).
2. Đọc `manifest.json` trong snapshot đó:
   - Với mọi đường dẫn trong `modified`: chép đè bản gốc từ snapshot về lại `d:\Unity\HappyBurger\<rel>`.
   - Với mọi đường dẫn trong `created`: xóa file tại `d:\Unity\HappyBurger\<rel>` (và xóa thêm `d:\Unity\HappyBurger\<rel>.meta` nếu Unity đã tự sinh ra).
3. Báo cáo rõ cho người dùng:
   - Đã dùng snapshot nào.
   - Danh sách file đã khôi phục và danh sách file mới tạo đã xóa.
4. Không xóa thư mục snapshot trong `D:\RollBackHPBG` trừ khi người dùng yêu cầu.
