# Chỉ số đo

Trang này liệt kê những gì chương trình đo khi chạy một solver, và cách mỗi số được tính. Cách chạy nằm
ở [running.md](running.md), thiết kế và kết quả nằm ở [solution.md](solution.md).

Chương trình có hai chế độ đo. Lệnh `sgp solve` chạy một instance và in các số đo của từng solver. Lệnh `sgp capacity`
quét cả một lưới instance, lưu từng lần chạy vào `raw.csv` và tổng hợp thành bốn file báo cáo.

## Một lần chạy

Mỗi lần chạy là một tiến trình con riêng, nên bộ nhớ của nó đo được riêng và một solver bị treo có thể bị kill sạch. Kết
luận của lần chạy do chương trình quyết định, không lấy theo lời solver: lịch nào solver báo là có đều được kiểm lại
bằng checker độc lập về ba điều kiện của bài toán.

| Chỉ số        | Ý nghĩa                                                                                                                                                       |
|---------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `status`      | Kết luận của chương trình cho lần chạy, xem bảng trạng thái bên dưới                                                                                          |
| `prep_s`      | CPU time dựng mô hình (user cộng system). Việc nạp thư viện và kiểm license chạy trước đó, không tính vào số này                                              |
| `solve_s`     | CPU time giải, gồm cả CPU time của tiến trình solver con (Kissat, CP Optimizer)                                                                               |
| `total_s`     | `prep_s` cộng `solve_s`, đều là CPU time như bài báo đo. Đây là số dùng để so sánh các solver                                                                 |
| `wall_s`      | Thời gian thực của cả tiến trình, do chương trình đo                                                                                                          |
| `overhead_s`  | `wall_s` trừ `total_s`: khởi động runtime, nạp license, đọc ghi file, thời gian chờ; có thể âm nhẹ khi solver dùng nhiều hơn một lõi                          |
| `peak_rss_mb` | Bộ nhớ thường trú cao nhất của cả cây tiến trình (tiến trình con và mọi tiến trình do nó sinh ra)                                                             |
| `detail`      | Giải thích ngắn khi kết quả không phải SAT hoặc UNSAT                                                                                                         |

Giới hạn thời gian là thời gian thực, áp cho phần dựng mô hình cộng phần giải: solver chỉ nhận phần thời gian còn lại
sau khi dựng mô hình. Với một luồng, CPU time và thời gian thực gần bằng nhau. Tiến
trình bị kill khi vượt giới hạn thêm 30 giây. Bộ nhớ được lấy mẫu mỗi 5 ms trong 200 ms đầu và mỗi 50 ms sau đó, nên một
tiến trình chỉ sống vài mili giây có thể bị đo thiếu. Trong file `raw.csv` còn có thêm hai cột: bộ nhớ cao nhất của
riêng một tiến trình trong cây (`peak_rss_max_proc_mb`) và mã thoát (`exit_code`, bằng -1 khi bị kill).

### Trạng thái

| Trạng thái         | Khi nào                                                                     |
|--------------------|-----------------------------------------------------------------------------|
| `SAT`              | Solver báo có lịch và lịch qua checker                                      |
| `UNSAT`            | Solver báo vô nghiệm trong giới hạn thời gian                               |
| `TIMEOUT`          | Solver bỏ cuộc (kể cả khi hết giờ) hoặc tổng thời gian vượt giới hạn        |
| `ERROR`            | Tiến trình lỗi hoặc đầu ra không đọc được                                   |
| `INVALID_SOLUTION` | Solver báo có lịch nhưng lịch vi phạm luật                                  |
| `INVALID_UNSAT`    | Solver báo vô nghiệm cho một instance mà solver khác đã giải ra lịch hợp lệ |

Chỉ `SAT` và `UNSAT` là câu trả lời đáng tin. `TIMEOUT` nghĩa là chưa kết luận, không phải vô nghiệm.

## Quét cả lưới

Lệnh `capacity` thử từng cặp (số nhóm, số người mỗi nhóm), tăng dần số tuần từ 2 cho đến khi solver không giải được nữa,
rồi thử thêm một lần ở số tuần đầu tiên vượt cận đếm. Mỗi instance chạy lặp lại nhiều lần nếu lần đầu giải được. Cấu
hình mặc định là giới hạn 300 giây, 3 lần lặp, 1 luồng, mỗi lần một run, các nhóm từ 2 đến 8 và cỡ nhóm từ 2 đến 5. Cấu
hình và thông tin máy (tên máy, hệ điều hành, số CPU, phiên bản runtime, thời điểm bắt đầu) được lưu trong
`metadata.json`. Chạy tiếp một thư mục cũ chỉ được phép khi cấu hình giống hệt.

Một instance được coi là giải được khi hơn một nửa số lần lặp ra câu trả lời, và thời gian của instance là trung vị của
các lần ra câu trả lời.

### raw.csv

Mỗi lần chạy là một dòng, ghi ngay khi chạy xong, nên bị ngắt giữa chừng chỉ mất lần đang chạy. Các cột: `solver`, `g`,
`p`, `w`, `n`, `expected`, `repetition`, `status`, `prep_s`, `solve_s`, `total_s`, `wall_s`, `overhead_s`,
`peak_rss_tree_mb`, `peak_rss_max_proc_mb`, `exit_code`, `parallelism`, `detail`. Cột `expected` bằng `UNSAT` khi số
tuần vượt cận đếm.

### summary.csv

Một dòng cho mỗi solver và instance, gồm số lần chạy theo từng trạng thái, trạng thái chung (`status`), cờ `solved`, và
các trung vị `median_prep_s`, `median_solve_s`, `median_total_s`, `median_wall_s`, `median_rss_mb`. Hai cột đo độ ổn
định giữa các lần lặp: `iqr_total_s` là khoảng giữa hai tứ phân vị của `total_s`, `cv_total` là độ lệch chuẩn chia cho
trung bình.

### scaling.csv

Gồm `solver`, `g`, `p`, `w`, `n`, `median_total_s` và `status`, dùng để vẽ thời gian giải theo kích thước instance.

### profile.csv

Performance profile. Với mỗi solver và mỗi hệ số τ (100 điểm cách đều theo thang log từ 1 đến 1000), cột `fraction` là
tỉ lệ instance mà thời gian của solver không quá τ lần thời gian của solver nhanh nhất ở instance đó. Instance không
solver nào giải được bị bỏ qua. Instance mà solver này không giải được thì tính là vô cùng.

### metrics.csv

Mỗi dòng là một chỉ số của một solver, so trên các instance mà ít nhất một solver đã chạy.

| Chỉ số                                                                   | Cách tính                                                                                                                                                        |
|--------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `sat_solved`, `unsat_proven`                                             | Số instance giải được với câu trả lời SAT, hoặc UNSAT                                                                                                            |
| `timeout_runs`, `error_runs`                                             | Số lần chạy (không phải số instance) kết thúc ở trạng thái đó                                                                                                    |
| `invalid_solution_runs`, `invalid_unsat_runs`, `invalid_total`           | Số lần chạy sai luật, sai kết luận vô nghiệm, và tổng của hai loại                                                                                               |
| `wmax_by_pair`                                                           | Với mỗi cặp nhóm và cỡ nhóm, số tuần lớn nhất w sao cho mọi số tuần từ 2 đến w đều ra lịch; bằng 1 khi không giải nổi 2 tuần                                     |
| `unique_solved`                                                          | Số instance chỉ solver này giải được                                                                                                                             |
| `par2_s`                                                                 | Thời gian trung bình trên mọi instance, trong đó instance không giải được tính bằng 2 lần giới hạn (không có giới hạn thì bằng 2 lần instance chậm nhất đã giải) |
| `median_total_s`, `median_prep_s`, `median_solve_s`, `median_overhead_s` | Trung vị trên các instance hoặc các lần chạy giải được                                                                                                           |
| `median_total_sat_s`, `median_total_unsat_s`                             | Trung vị `median_total_s`, tách riêng ca SAT và ca UNSAT                                                                                                         |
| `median_cv`, `median_iqr_s`                                              | Trung vị độ biến thiên giữa các lần lặp, trên các instance có ít nhất 2 lần giải được                                                                            |
| `rho_tau2`, `rho_tau10`                                                  | Giá trị performance profile tại τ bằng 2 và 10                                                                                                                   |
| `median_peak_rss_mb`, `max_peak_rss_mb`                                  | Trung vị và giá trị lớn nhất của bộ nhớ đỉnh trên mọi lần chạy                                                                                                   |

## Không đo

Chương trình chưa ghi số liệu bên trong từng solver: số biến, số mệnh đề, kích thước file CNF của SAT, số lần thất bại
và số nhánh của CP, số nút và tổng phạt tốt nhất theo thời gian của ILP. Các số này chỉ có khi chạy tay từng công cụ.
