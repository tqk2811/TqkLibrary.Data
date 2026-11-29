# Backlog TqkLibrary.Data

Việc còn treo / nên làm. Mục `[Cao]` xếp đầu. Xử lý xong thì xoá mục trong cùng commit với bản sửa.

### [Cao] `SaveJsonData.Dispose()` bỏ mất lần lưu đang chờ

- **Vấn đề**: `TriggerSave()` chỉ khởi động lại timer (debounce 500 ms). `Dispose(bool)` chỉ `_timer.Dispose()`, không flush, nên thay đổi gọi `TriggerSave()` ngay trước khi dispose (vd lúc đóng app) không bao giờ được ghi. Finalizer cũng gọi `_timer.Dispose()` trên object managed.
- **Vị trí**: `TqkLibrary.Data.Json/SaveJsonData.cs:70-85`, `:116-120`.
- **Vì sao**: mất dữ liệu người dùng. Nên ghi nhận cờ "có lưu chờ" và `ForceSave()` khi `disposing`.
- **Ngày ghi**: 2026-11-30

### [Vừa] `SaveJsonData.ForceSave()` không đồng bộ và ghi file không nguyên tử

- **Vấn đề**: `ForceSave()` chạy trên thread timer và có thể chạy song song với lời gọi `ForceSave()` từ người dùng; không lấy `_lock` (chỉ `Load` lấy). `File.WriteAllText` ghi đè trực tiếp file đích.
- **Vị trí**: `TqkLibrary.Data.Json/SaveJsonData.cs:95-111` (ghi ở dòng 99).
- **Vì sao**: hai lần ghi đồng thời gây `IOException`; app chết giữa chừng để lại file JSON hỏng/cụt. Nên khoá + ghi file tạm rồi `File.Replace`/`Move`.
- **Ngày ghi**: 2026-11-30

### [Vừa] `_ReadRow`: property dictionary có sẵn không nhận dữ liệu `ColRange`

- **Vấn đề**: nhánh property đã có giá trị và không phải `ICollection<string>` gán `pInstance = (IDictionary<string, string>)pInstance;` thay vì `dictionary = ...`. Sau đó `dictionary` null nên tạo dictionary cục bộ mới, dữ liệu đọc được không vào property.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:436-442`.
- **Vì sao**: model khởi tạo sẵn `Dictionary<string,string>` cho cột `ColRange` luôn đọc ra rỗng.
- **Ngày ghi**: 2026-11-30

### [Vừa] Vòng đọc dòng dùng `< Rows.EndRow` nên bỏ dòng cuối

- **Vấn đề**: `EndRow` là chỉ số dòng cuối (bao gồm) nhưng vòng lặp dùng `i < excelWorksheet.Rows.EndRow`. Riêng `_AppendNewDatasAsync` lại dùng `<=`.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:304`; `TqkLibrary.Data.Excel/ExcelServiceReadLine.cs:48`.
- **Vì sao**: dòng dữ liệu cuối không được đọc. Khi sửa nên xem lại có nên dùng `Dimension` thay cho `Rows` để giới hạn vùng thật có dữ liệu.
- **Ngày ghi**: 2026-11-30

### [Vừa] `lastEmptyRow` dùng chung cho mọi kiểu/sheet

- **Vấn đề**: `lastEmptyRow` là một field của service, không theo `typeof(T)` hay sheet. Append kiểu A rồi kiểu B (sheet khác) sẽ bắt đầu dò từ dòng của sheet A.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:140`, `:152`, `:184-187`.
- **Vì sao**: ghi đè/nhảy dòng sai ở sheet thứ hai. Nên lưu theo `Dictionary<Type,int>` như `ExcelServiceReadLine`.
- **Ngày ghi**: 2026-11-30

### [Vừa] `RamCache.Keys`/`Values` đọc `Dictionary` ngoài lock

- **Vấn đề**: getter `Keys`/`Values` gọi `ClearTimeout()` (có lock) rồi `_dict.Keys.ToArray()` / `_dict.Values...` ngoài lock, trong khi `Add` ghi trong lock.
- **Vị trí**: `TqkLibrary.Data.Cache/RamCache.cs:22-36`.
- **Vì sao**: đọc song song với `Add` từ thread khác có thể ném `InvalidOperationException` hoặc hỏng trạng thái `Dictionary`.
- **Ngày ghi**: 2026-11-30

### [Vừa] Static ctor ép `ExcelPackage.LicenseContext = Commercial` cho toàn process

- **Vấn đề**: thư viện tự đặt license EPPlus là Commercial trong static ctor của `BaseExcelService`, ghi đè lựa chọn của app dùng thư viện.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:20-23`.
- **Vì sao**: app không có license thương mại vẫn bị khai báo Commercial (vấn đề tuân thủ license); nên để app tự đặt.
- **Ngày ghi**: 2026-11-30

### [Thấp] `SaveJsonData.SaveAsync` bỏ qua `CancellationToken`

- **Vấn đề**: tham số `cancellationToken` không được dùng; `TaskCompletionSource` tạo không có `RunContinuationsAsynchronously` nên continuation chạy trên thread timer.
- **Vị trí**: `TqkLibrary.Data.Json/SaveJsonData.cs:126-144`.
- **Vì sao**: người gọi không huỷ được lúc chờ lưu.
- **Ngày ghi**: 2026-11-30

### [Thấp] `GetDatasAsync` không truyền `CancellationToken` vào phần đọc

- **Vấn đề**: token chỉ dùng cho `LockAsync`, `_GetDatas<T>` không nhận token.
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:282-289`.
- **Vì sao**: đọc file lớn không huỷ được.
- **Ngày ghi**: 2026-11-30

### [Thấp] Append vào file mới tạo sheet tên `typeof(T).Name`, không theo `SheetIndexAttribute`

- **Vấn đề**: file chưa tồn tại thì `Worksheets.Add(typeof(T).Name)`; các lần đọc/ghi sau tìm sheet theo `SheetIndexAttribute` (tên/index khác) nên có thể ném "Sheet not found".
- **Vị trí**: `TqkLibrary.Data.Excel/BaseExcelService.cs:157`.
- **Vì sao**: hành vi không nhất quán giữa ghi và đọc.
- **Ngày ghi**: 2026-11-30
