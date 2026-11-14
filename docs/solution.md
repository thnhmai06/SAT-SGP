# Giải Social Golfer Problem theo NSE

## Tóm tắt

Dự án đưa lời giải của bài báo "An efficient SAT encoding for solving the Social Golfer Problem" (Kieu, Nguyen, To,
RAIRO-OR 2026) thành ứng dụng. Bài báo đề xuất mã hóa NSE: biến ba chỉ số G[i,k,l], bộ đếm tuần tự mới (NSC) cho ràng
buộc "đúng p người mỗi nhóm", và phá đối xứng tĩnh. Đó là lời giải tốt nhất mà bài báo đo được, nên cả ba solver của dự
án cùng dựa trên một mô hình NSE. Mỗi solver diễn đạt mô hình đó bằng cấu trúc riêng của công cụ, và mỗi solver chỉ có
một cấu hình: cấu hình nhanh nhất để ra một lịch.

| Hướng | Công cụ          | Cách diễn đạt NSE                                                                      |
|-------|------------------|----------------------------------------------------------------------------------------|
| SAT   | Kissat 4.0.4     | Các mệnh đề (1) đến (12) của bài báo, bỏ phần đã đúng sẵn nhờ vị trí cố định (2.4)     |
| CP    | IBM CP Optimizer | Biến nguyên "nhóm của người i ở tuần l", `distribute`, `allDiff` gộp, search mặc định  |
| ILP   | Gurobi           | Biến nhị phân x[i,k,l], ràng buộc AND cho cặp gặp nhau, hàng clique, bài khả thi thuần |

Những phần của bài báo chỉ phục vụ so sánh nghiên cứu bị bỏ: các mã hóa đối chứng (TME, SCE, BINO, ADDER, BDD, CARD),
việc quét hoán vị thứ tự ràng buộc, Glucose3 và PBLib. Dự án cũng bỏ việc kiểm proof DRAT và lịch gần hợp lệ của mô
hình cũ, vì không phần nào của bài báo cần đến chúng.

CP và ILP không học mệnh đề như solver SAT, nên ngoài NSE chúng nhận thêm vài hệ quả của (10) viết ở dạng gộp native
(mục 3.4). Đây là ràng buộc dư thừa, không đổi tập lịch, và chỉ được giữ khi đo thấy nhanh hơn.

## 1. Bài toán

Có n = g × p người chơi golf. Mỗi tuần họ chia thành g nhóm, mỗi nhóm p người. Hai người đã chung nhóm một lần thì không
được chung nhóm lần nữa. Instance được viết là g-p-w, với w là số tuần. Một lịch hợp lệ thỏa ba điều kiện: mỗi người
thuộc đúng một nhóm trong mỗi tuần, mỗi nhóm có đúng p người, và mỗi cặp chung nhóm tối đa một lần.

Dự án giải bài khả thi: với g-p-w cho trước, tìm một lịch hoặc kết luận không có lịch. Bài tối ưu (w lớn nhất cho g-p)
được làm bằng cách giải lần lượt nhiều giá trị w (lệnh `capacity`, xem [metric.md](metric.md)).

Tài liệu đánh số người, nhóm và tuần từ 1 như bài báo. Mã nguồn đánh số từ 0, nên tuần 1 của tài liệu là tuần 0 trong
mã.

## 2. Mô hình NSE chung

`Layout` trong `src/Solvers/Common` giữ phần ba solver dùng chung: các con số của instance và những vị trí đã cố định.
Mỗi solver đọc cùng một `Layout`, nên ba mô hình có cùng tập lịch.

### 2.1. Ràng buộc cơ bản

Biến G[i,k,l] đúng khi người i ở nhóm k trong tuần l. Bài báo đặt bốn ràng buộc:

- (1) mỗi người ở đúng một nhóm mỗi tuần;
- (2) đến (9) là bộ đếm NSC, buộc mỗi nhóm mỗi tuần có đúng p người;
- (10) với mọi hai tuần l < l′, mọi nhóm k, k′ và mọi cặp i < j: ¬G[i,k,l] ∨ ¬G[j,k,l] ∨ ¬G[i,k′,l′] ∨ ¬G[j,k′,l′],
  tức là hai người chung nhóm tối đa một tuần.

NSC dùng biến phụ R[i,j]: "ít nhất j trong i người đầu ở nhóm này". Mệnh đề (2), (4), (5) đẩy R lên khi có thêm người,
(3), (6), (7) giữ R không vượt số người thật, (8) buộc ít nhất p và (9) buộc nhiều nhất p. Dạng CNF của (8) là hai mệnh
đề R[n−1,p] ∨ G[n] và R[n−1,p] ∨ R[n−1,p−1]. Mỗi nhóm mỗi tuần cần p(n−1) − p(p−1)/2 biến R.

### 2.2. Phá đối xứng

SB1 (11) cố định tuần 1: nhóm k gồm người (k−1)p+1 đến kp. SB2 (12) cố định người i vào nhóm i ở mọi tuần từ tuần 2, với
i ≤ min(g, p). Hai quy tắc này không làm mất lịch nào: mọi lịch đều đổi tên người và nhóm được về dạng đó.

### 2.3. Instance p-p-(p+1)

Bài báo bổ sung cho dạng p-p-(p+1) các ràng buộc tĩnh của Liu, Löffler và Hofstedt (ICAART 2019). Ở dạng này mọi cặp gặp
nhau đúng một lần. Dự án áp hai ràng buộc đã có lập luận chặt:

- C8: mỗi người từ p+1 trở đi ở một nhóm khác nhau trong mỗi tuần từ tuần 2. Người đó phải gặp mỗi người 1..p đúng một
  lần, mà theo SB2 thì người 1..p ở nhóm 1..p cố định qua các tuần, nên mỗi tuần người đó gặp đúng một người trong số
  này.
- C9: tuần 2, người j (đánh số từ 0, j ≥ p) ở nhóm j mod p. Đây là phá đối xứng: p người cùng nhóm tuần 1 phải tách ra p
  nhóm khác nhau ở tuần 2, và việc đổi chỗ hai người cùng nhóm tuần 1 cho ra lịch tương đương.

Với C9, toàn bộ tuần 2 của p-p-(p+1) đã cố định.

Liu và cộng sự còn dùng các ràng buộc phỏng đoán cho từng họ instance riêng: C10, C11, C12 và hàng 2 của GS2 cho 9-9-10;
mẫu GS2 cố định cùng C13, C14 cho p nguyên tố (11-11-12, 13-13-14); C15, C16 cho 8-8-9. Các ràng buộc này chưa được
chứng minh, và bản in có lỗi: công thức C10 lệch một chỉ số và mâu thuẫn với C9, còn công thức C11 trái với chính Bảng 4
của bài. Mã dùng bản đã sửa theo đúng ý lời văn: C10 là "GS2 bằng chuyển vị của nó", C11 là AllDifferent trên đường chéo
chính của GS2. Công thức đầy đủ và cách đọc ở Phụ lục A.

Mẫu GS2 cho p nguyên tố được sinh như Liu làm: tìm hình vuông Latin đối xứng s×s, đường chéo chính khác nhau, có hàng 0,
hàng 1 và "bậc thang" cố định (lớp `Square`, tìm kiếm quay lui). Với p = 13 kết quả trùng đúng Bảng 4 của Liu.

`Layout` gom mọi ràng buộc này thành bốn loại mà ba solver cùng đọc: ô cố định, tập ô khác nhóm nhau (C8, C11, C12,
C16 và các ràng buộc ở mục 3.4), cặp ô cùng nhóm (C10) và ràng buộc bảng (C13, C14). Khi có ràng buộc phỏng đoán,
`Layout.Conjectural` bật, và cả ba solver trả Unknown thay vì vô nghiệm, vì ràng buộc phỏng đoán có thể cắt mất mọi
lịch.

### 2.4. Lược mệnh đề đã thỏa

Mệnh đề (10) có cỡ O(w²g²n²). Khi một biến của nó đã cố định bởi SB1, SB2 hoặc C9, mệnh đề có thể đã đúng sẵn hoặc có
một literal chắc chắn sai. Bộ mã hóa SAT bỏ các mệnh đề đúng sẵn và bỏ các literal chắc chắn sai. Tập lịch không đổi và
số biến vẫn khớp Bảng 10 của bài báo, nhưng số mệnh đề nhỏ hơn số trong bảng. Đây là chỗ duy nhất mã khác nguyên văn
bài báo.

Việc lược được giữ vì nó giảm số mệnh đề khoảng ba lần mà không làm Kissat chậm đi. Chạy Kissat trực tiếp, giới hạn 300
giây:

| Instance | Mệnh đề, nguyên văn | Mệnh đề, đã lược | Bảng 10 | Kissat, nguyên văn | Kissat, đã lược |
|----------|---------------------|------------------|---------|--------------------|-----------------|
| 3-2-2    | 296                 | 167              | 280     |                    |                 |
| 5-5-6    | 126 045             | 44 125           | 126 445 |                    |                 |
| 6-6-7    | 510 870             | 197 190          | 512 148 | hết giờ            | hết giờ         |
| 7-7-8    | 1 689 611           | 723 338          | 1,7·10⁶ | S 31,1 s           | S 44,5 s        |

Bản nguyên văn lệch Bảng 10 chưa đến 0,3% ở các ca lớn. Cả hai bản đều không đạt thời gian của bài báo ở 6-6-7 (U 2,7 s)
và 7-7-8 (S 4,4 s), nên khoảng cách đó không đến từ việc lược (mục 5.3).

NSC chỉ sinh cho tuần 2 trở đi, vì tuần 1 đã cố định toàn bộ. Số biến khi đó bằng n·g·w + g(w−1)[p(n−1) − p(p−1)/2],
khớp mọi dòng Bảng 10 đã kiểm, ví dụ 3-2-2 có 63 biến, 5-5-6 có 3 500 và 9-9-10 có 62 694. Riêng với g = 1 thì một nhóm
chứa tất cả mọi người, (1) đã đủ và không cần bộ đếm.

## 3. Ba solver

### 3.1. SAT

`SatEncoder` sinh mệnh đề theo thứ tự (1), (2)–(9), (10), rồi các vị trí cố định ((11), (12), C9 và các ô cố định của
Liu) dưới dạng mệnh đề đơn, rồi các ràng buộc còn lại của `Layout`. `Counter` là NSC. Mệnh đề (1) gồm
một mệnh đề "ít nhất một" và các mệnh đề cặp "nhiều nhất một". Kissat chạy một luồng với tham số mặc định.

### 3.2. CP

Biến X[i,l] ∈ {0..g−1} là nhóm của người i ở tuần l, nên (1) đúng sẵn và không cần ràng buộc. Mỗi tuần có một
`distribute` buộc mỗi nhóm có đúng p người. Với mỗi cặp i < j, `sum([(X[i,l]==X[j,l]) cho mọi l]) <= 1` diễn đạt (10).
Các vị trí cố định là miền một giá trị, mỗi tập trong `Layout.Different` là một `allDiff`. Search để mặc định của CP
Optimizer.

### 3.3. ILP

Biến nhị phân x[i,k,l] như G của bài báo. Σ_k x[i,k,l] = 1 là (1), Σ_i x[i,k,l] = p là cỡ nhóm. Với mỗi cặp, mỗi nhóm
và mỗi tuần, z = x[i,k,l] AND x[j,k,l] qua `addGenConstrAnd`, và Σ_{k,l} z ≤ 1 là (10). Các vị trí cố định là cận của
biến. Mỗi tập trong `Layout.Different` là một hàng Σ x ≤ 1 cho mỗi nhóm, và = 1 khi tập có đúng g ô, vì khi đó mỗi nhóm
nhận đúng một ô. Mô hình không có hàm mục tiêu và để tham số mặc định của Gurobi.

### 3.4. Nâng mệnh đề SAT lên ràng buộc gộp

Trong SAT, (10) chỉ là rất nhiều mệnh đề bốn literal, và solver CDCL học được hệ quả của chúng. CP và ILP thì không:
dạng từng cặp của (10) cho CP suy luận yếu, và cho ILP phần nới lỏng LP gần như vô dụng, vì x ≈ 1/g làm mọi z bằng 0.
Vì vậy CP và ILP nhận thêm các hệ quả của (10) viết ở dạng gộp. Đây là ràng buộc dư thừa: tập lịch không đổi, nên kết
luận vô nghiệm vẫn đúng.

- Những người chung nhóm ở tuần 1 thì ở các nhóm khác nhau trong mọi tuần sau. Với p-p-(p+1), C9 cố định cả tuần 2,
  nên các nhóm tuần 2 cũng vậy từ tuần 3 (C12 của Liu, đúng cho mọi p-p-(p+1)). `Layout` đưa chúng vào `Different`:
  CP viết thành `allDiff`, ILP thành hàng clique, SAT thành các mệnh đề cặp mà (10) đã lược sinh ra sẵn.
- Khi độ dư bằng 0 (n − 1 = w(p − 1), `Layout.Tight`), mỗi cặp phải gặp đúng một lần. CP đổi `<= 1` của (10) thành
  `== 1`. SAT giữ nguyên, vì diễn đạt "ít nhất một lần" trong CNF cần thêm biến. ILP cũng giữ nguyên, vì đo thấy
  Gurobi chậm đi.

Mỗi thay đổi được giữ lại sau khi đo riêng, giới hạn 120 giây, đo CPU time, so với bản chưa có chúng:

| Solver | Instance | Trước | Ràng buộc gộp | + "đúng một lần" |
|---|---|---|---|---|
| CP | 7-7-8 | S 5,6 | S 5,9 | S 2,0 |
| CP | 5-3-7 | S 0,12 | S 0,15 | S 0,08 |
| CP | 9-3-11 | S 0,63 | | S 0,64 |
| CP | 6-6-7, 6-3-8 | T | | T |
| ILP | 5-3-6 | S 1,5 | S 6,1 | không áp (d > 0) |
| ILP | 5-3-7 | S 22,2 | S 19,8 | S 62,6 (bỏ) |
| ILP | 8-4-6 | S 25,1 | S 15,0 | không áp |
| ILP | 9-4-7 | S 57,0 | S 49,3 | không áp |
| ILP | 8-4-7, 7-7-8, 6-6-7 | T | T | T |

Ràng buộc gộp giúp ILP ở các ca lớn hơn, đổi lại chậm hơn ở 5-3-6 vốn đã nhanh; với CP chúng trung tính. "Đúng một lần"
giúp CP rõ ở 7-7-8.

## 4. Xử lý một instance

Mỗi instance đi qua các bước: dựng mô hình, gọi solver, giải mã, kiểm bằng checker độc lập. Checker kiểm lại ba điều
kiện trên lịch đầu ra và không dùng lại mã mô hình. Thời gian dựng mô hình được báo riêng với thời gian giải, cả hai là
CPU time như bài báo đo, gồm cả CPU của tiến trình solver con. Giới hạn thời gian là thời gian thực, áp cho cả hai cộng
lại. Một solver trả về có lịch, vô nghiệm hoặc chưa kết luận; chương trình còn ghi các
trạng thái lỗi, liệt kê ở [metric.md](metric.md).

Lệnh `solve` nhận một instance hoặc một file danh sách. File `data/paper-66.txt` chứa 66 instance của Bảng 10 trong bài
báo, để kiểm ứng dụng trên đúng bộ chuẩn của bài.

## 5. Kết quả

### 5.1. Cách đo so với bài báo

| | Bài báo | Dự án |
|---|---|---|
| Sinh CNF | Python 3.8 | C# / .NET 10 |
| SAT solver | Kissat 4.0.2 | Kissat 4.0.4 |
| Máy | Google Cloud, 8 vCPU, 64 GB RAM | Intel Core i7-11370H, 15 GB RAM |
| Giới hạn | 900 giây | 900 giây (lần đo chính); 30 và 120 giây ở các lần đo sơ bộ dưới đây |
| Thời gian | CPU time | CPU time từ commit `ac91385`; các lần đo trước đó là thời gian thực |
| Thứ tự ràng buộc | Thử mọi hoán vị các tập ràng buộc, báo lần chạy tốt nhất cho từng instance | Một thứ tự cố định |

Dòng cuối là khác biệt lớn nhất. Đổi thứ tự các tập mệnh đề không đổi công thức, nhưng đổi đường tìm kiếm của Kissat, và
thời gian có thể lệch hàng trăm lần. Số trong Bảng 10 là lần chạy may nhất trong nhiều lần thử, không phải thời gian
của một cấu hình cố định. Bài báo không công bố thứ tự thắng ở từng instance. Với một luồng, CPU time và thời gian thực
lệch nhau dưới 1% (6-6-7 bằng SAT: 384,6 giây CPU, 386,6 giây thực).

### 5.2. Bộ 66 instance, 30 giây

Đo ở commit `2ace861`, trước khi có ràng buộc phỏng đoán của Liu và các ràng buộc gộp ở mục 3.4, bằng thời gian thực.
Chạy 64 trong 66 instance; 11-11-12 và 13-13-14 đo riêng ở mục 5.3. Chữ S là có lịch, U là vô nghiệm, T là hết giờ; số
là giây, gồm cả dựng mô hình. Không lần chạy nào cho lịch sai hay kết luận trái với solver khác.

| Instance | SAT | CP | ILP |
| --- | --- | --- | --- |
| 3-2-2 | S 0,05 | S 0,04 | S 0,02 |
| 3-6-6 | U 0,05 | U 0,03 | U 0,02 |
| 3-8-5 | U 0,05 | U 0,03 | U 0,02 |
| 3-9-5 | U 0,06 | U 0,03 | U 0,03 |
| 3-9-6 | U 0,06 | U 0,03 | U 0,03 |
| 4-3-3 | S 0,04 | S 0,04 | S 0,03 |
| 4-7-6 | U 0,06 | U 0,03 | U 0,04 |
| 4-8-7 | U 0,07 | U 0,04 | U 0,05 |
| 4-9-7 | U 0,07 | U 0,04 | U 0,06 |
| 5-3-2 | S 0,04 | S 0,04 | S 0,03 |
| 5-3-3 | S 0,07 | S 0,05 | S 0,04 |
| 5-3-4 | S 0,10 | S 0,06 | S 0,03 |
| 5-3-5 | S 0,14 | S 0,04 | S 0,05 |
| 5-3-6 | S 0,32 | S 0,05 | S 1,58 |
| 5-3-7 | S 0,29 | S 0,12 | S 21,15 |
| 5-4-4 | S 0,13 | S 0,05 | S 0,24 |
| 5-5-6 | S 0,16 | S 0,05 | S 0,60 |
| 5-7-5 | U 0,06 | U 0,04 | U 0,05 |
| 5-8-3 | U 0,04 | U 0,04 | U 0,04 |
| 5-10-4 | U 0,06 | U 0,05 | U 0,07 |
| 5-10-5 | U 0,08 | U 0,04 | U 0,08 |
| 6-3-8 | T | T | T |
| 6-4-7 | T | T | T |
| 6-5-5 | T | T | T |
| 6-5-6 | T | T | T |
| 6-6-3 | S 0,06 | S 0,06 | S 0,17 |
| 6-6-7 | T | T | T |
| 6-7-4 | U 0,06 | U 0,04 | U 0,06 |
| 6-9-4 | U 0,07 | U 0,04 | U 0,09 |
| 7-3-10 | T | T | T |
| 7-4-2 | S 0,06 | S 0,05 | S 0,07 |
| 7-6-3 | S 0,36 | S 0,06 | S 3,39 |
| 7-7-3 | S 0,58 | S 0,05 | S 0,34 |
| 7-7-8 | T | S 5,76 | T |
| 8-3-10 | S 7,32 | S 8,90 | T |
| 8-4-2 | S 0,04 | S 0,04 | S 0,05 |
| 8-4-3 | S 0,06 | S 0,04 | S 0,08 |
| 8-4-4 | S 0,07 | S 0,05 | S 0,10 |
| 8-4-5 | S 0,09 | S 0,06 | S 0,09 |
| 8-4-6 | S 2,42 | S 0,05 | S 26,37 |
| 8-4-7 | S 3,00 | S 0,35 | T |
| 8-4-8 | T | T | T |
| 8-4-9 | T | T | T |
| 8-4-10 | T | T | T |
| 8-8-9 | T | T | T |
| 8-10-3 | U 0,09 | U 0,05 | U 0,16 |
| 9-3-11 | T | S 0,59 | T |
| 9-3-12 | T | T | T |
| 9-4-6 | S 2,36 | S 0,06 | S 0,76 |
| 9-4-7 | S 2,67 | S 0,08 | T |
| 9-4-8 | S 5,00 | S 0,24 | T |
| 9-4-9 | T | T | T |
| 9-4-10 | T | T | T |
| 9-5-2 | S 0,07 | S 0,05 | S 0,16 |
| 9-9-3 | S 2,32 | S 0,09 | S 1,19 |
| 9-9-10 | T | T | T |
| 10-3-13 | T | T | T |
| 10-6-7 | T | T | T |
| 10-9-3 | S 2,98 | S 0,14 | T |
| 11-6-2 | S 0,10 | S 0,05 | S 0,34 |
| 13-7-2 | S 0,11 | S 0,06 | S 2,66 |
| 15-8-2 | S 0,16 | S 0,09 | S 8,02 |
| 17-9-2 | S 0,34 | S 0,12 | T |
| 19-10-2 | S 0,63 | S 0,16 | T |
| Giải được | 46 | 48 | 39 |

CP giải nhiều nhất và nhanh nhất ở gần như mọi ca, và là hướng duy nhất giải 7-7-8 và 9-3-11 trong 30 giây. SAT đứng
sau, ILP chậm hơn một đến hai bậc ở các ca lớn. Mọi ca vô nghiệm của bảng (p > g) đều được cả ba chứng minh trong chưa
đến 0,2 giây.

### 5.3. Instance p-p-(p+1)

Đo ở commit `a163299`, sau khi có đủ ràng buộc của Liu (mục 2.3), giới hạn 120 giây, thời gian thực:

| Instance | Ràng buộc Liu | SAT | CP | ILP | Bài báo, SAT | Liu, CP |
|---|---|---|---|---|---|---|
| 6-6-7 | C8, C9 | T | T | T | U 2,7 | U 25 |
| 7-7-8 | C8, C9 | S 52,4 | S 6,1 | T | S 4,4 | S 111 |
| 8-8-9 | + C15, C16 | T | T | T | S 9,3 | S 12 |
| 9-9-10 | + C10, C11, C12, hàng 2 GS2 | T | T | T | S 381 | S 2 559 |
| 11-11-12 | + GS2 cố định, C13, C14 | S 41,2 | S 5,8 | T | S 147 | S 62 |
| 13-13-14 | + GS2 cố định, C13, C14 | T | T | T | T | S 2 563 |

Ràng buộc cho p nguyên tố có tác dụng rõ: 11-11-12 nhanh hơn cả bài báo lẫn Liu. 8-8-9 và 9-9-10 thì cả ba solver hết
giờ dù mô hình khớp các ràng buộc Liu dùng. SAT 13-13-14 cần 5,6 GB bộ nhớ.

Với giới hạn 900 giây của bài báo, 6-6-7 được chứng minh vô nghiệm: SAT trong 384,6 giây CPU (commit `ac91385`), ILP
trong 624 giây thời gian thực (commit `a163299`); CP hết giờ. Kết luận này chắc chắn, vì 6-6-7 chỉ dùng C8 và C9, hai
ràng buộc đã chứng minh. Khoảng cách với 2,7 giây của bài báo chủ yếu đến từ việc bài báo báo lần chạy tốt nhất trên các
thứ tự ràng buộc (mục 5.1). Một nguyên nhân khác có thể là bài báo dùng bộ ràng buộc Liu khác bản ICAART mà mã cài
(phụ lục A).

## 6. Giới hạn

Mệnh đề (10) lớn nhanh: 13-13-14 theo bài báo có khoảng 2,2·10⁸ mệnh đề. Bộ nhớ và thời gian dựng CNF là giới hạn đầu
tiên của hướng SAT ở các instance lớn, kể cả sau khi lược.

Bài báo đếm 280 mệnh đề cho 3-2-2, còn đếm tay theo công thức của bài ra 296. Chênh lệch này chưa được giải thích, và mã
không chỉnh công thức để khớp số.

Các ràng buộc phỏng đoán của Liu (mục 2.3) chỉ áp đúng cho các họ Liu đã dùng: p = 8, p = 9 và p nguyên tố từ 11. Các
p-p-(p+1) khác (ví dụ 10-10-11, 12-12-13) chỉ có C8, C9 và C12. Bài báo trích bản Springer của Liu, bản mã chưa đọc
được, nên bộ ràng buộc có thể khác bộ bài báo đã dùng.

Các bảng ở mục 5 đo ở các commit khác nhau và với giới hạn khác nhau, nên chỉ so được trong cùng một bảng. Bộ 66
instance chưa được đo lại với giới hạn 900 giây và CPU time.

## Phụ lục A. Ràng buộc phỏng đoán của Liu

Phụ lục này chép nguyên văn các ràng buộc phỏng đoán của Liu, Löffler và Hofstedt (ICAART 2019, mục 4) và cách mã đọc
chúng. Bài của Liu dùng ma trận G[i][j] là nhóm của người j ở tuần i, tuần và người đánh số từ
0, nhóm đánh số từ 1. GS_k là khối của G gồm các hàng 1..w−1 và các cột (k−1)s..ks−1, với s = p; ở dạng p-p-(p+1) mỗi
GS_k là ma trận s×s. Bản mở rộng trên Springer ("Social Golfer Problem Revisited", LNAI 11978) không đọc được, nên mọi
công thức dưới đây lấy từ bản ICAART.

| Ràng buộc | Công thức in trong bài | Áp cho | Tình trạng |
|---|---|---|---|
| C10 | 0 < i < w, s ≤ j < 2s: G[i][j] = G[j−s][i+s] | 9-9-10 | Phỏng đoán "GS_2 đối xứng". Công thức in lệch một chỉ số và mâu thuẫn với C9 (tại i = 1, j = s nó buộc G[1][s] = 2, C9 buộc 1). Ý đúng là G[i][j] = G[j−s+1][i+s−1] |
| C11 | 0 < i < w, s ≤ j < 2s: G[i][j] ≠ G[i+1][j+1] | 9-9-10 | Quan sát trên 5-5-6 và 7-7-8 rồi áp như phỏng đoán. Công thức in trái với Bảng 4 của chính bài 20 lần; ý của lời văn là AllDifferent trên đường chéo chính của GS_2 |
| C12 | 1 < i < w, s ≤ j < j′ < n, j mod s = j′ mod s: G[i][j] ≠ G[i][j′] | 9-9-10 (mã: mọi p-p-(p+1)) | Hệ quả đúng, không phải phỏng đoán: hai người đã gặp ở tuần 2 không gặp lại. Mô hình NSE đã suy ra nó từ (10) |
| Hàng 2 của GS_2 | (G[2][s], …, G[2][2s−1]) = [2, s, 1, 3, 4, …, s−1] | 9-9-10 | Giả định từ lời giải 5-5-6 và 7-7-8 |
| GS_2 cố định | Hình vuông Latin đối xứng s×s, đường chéo chính khác nhau, hàng 0 = [1..s], hàng 1 = [2, s, 1, 3, …, s−1], hàng s−1 từ cột 2 = [2, 1, 3, …, s−2], mỗi hàng trên ngắn đi một ô và lùi sang phải một cột, đến hàng 2 chỉ còn {2} | 11-11-12, 13-13-14 | Mẫu quan sát; bài giải một mô hình CP riêng để ra GS_2. Bài chỉ in GS_2 cho 13-13-14 (Bảng 4) |
| C13, C14 | PT = {(G[i][s], …, G[i][2s−1]) : 2 ≤ i < w}; với 2 ≤ i < w, 2s ≤ j < n, j mod s = 0: (G[i][j], …, G[i][j+s−1]) ∈ PT | 11-11-12, 13-13-14 | Quan sát "các GS_k còn lại là hoán vị hàng của GS_2"; bài nói nó không đúng ở 9-9-10. Khoảng s ≤ j < 2s trong định nghĩa PT in mơ hồ, đọc là j = s |
| C15 | 0 < i < w: G[i][i+s−1] = 1 | 8-8-9 | Phỏng đoán từ 4-4-5: đường chéo chính của GS_2 toàn 1 |
| C16 | 0 < i < i′ < w, 2s ≤ j < j′ < n, j/s = j′/s, j mod s + 1 = i, j′ mod s + 1 = i′: G[i][j] ≠ G[i′][j′] | 8-8-9 | Phỏng đoán từ 4-4-5: đường chéo chính của mỗi GS_k với k ≥ 3 khác nhau từng đôi |

Liu chứng minh 6-6-7 vô nghiệm chỉ với C8 và C9, và giải 8-8-9 trong 12 giây, 9-9-10 trong 2 559 giây, 11-11-12 trong
62 giây, 13-13-14 trong 2 563 giây (Choco 4.0.6). Trong mã, C12 được thêm cho mọi p-p-(p+1), vì nó là
ràng buộc dư thừa đúng (mục 3.4).

## Nguồn tham khảo

- Kieu, Nguyen,
  To. [An efficient SAT encoding for solving the Social Golfer Problem](https://www.rairo-ro.org/articles/ro/pdf/2026/01/ro250245.pdf).
  RAIRO-Oper. Res. 60 (2026) 173–199.
- Liu, Löffler,
  Hofstedt. [Solving the Social Golfers Problems by Constraint Programming in Sequential and Parallel](https://www.scitepress.org/Papers/2019/72523/72523.pdf).
  ICAART 2019.
