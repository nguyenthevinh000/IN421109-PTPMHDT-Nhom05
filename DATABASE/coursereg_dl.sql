-- BẢNG TÀI KHOẢN
INSERT INTO coursereg.tai_khoan (
    ten_dang_nhap,
    email,
    mat_khau_ma_hoa,
    vai_tro
)
VALUES
('admin', 'admin@coursereg.com', 'HASH_DEMO_ADMIN', 'QUAN_TRI_VIEN'),
('sv001', 'sv001@coursereg.com', 'HASH_DEMO_SV001', 'SINH_VIEN'),
('sv002', 'sv002@coursereg.com', 'HASH_DEMO_SV002', 'SINH_VIEN'),
('sv003', 'sv003@coursereg.com', 'HASH_DEMO_SV003', 'SINH_VIEN');

-- BẢNG NGÀNH HỌC
INSERT INTO coursereg.nganh_hoc (
    ma_nganh,
    ten_nganh
)
VALUES
('CNTT', 'Công nghệ thông tin'),
('KT', 'Kế toán'),
('QTKD', 'Quản trị kinh doanh'),
('NNT', 'Ngôn ngữ Anh');

-- BẢNG SINH VIÊN
INSERT INTO coursereg.sinh_vien (
    ma_tai_khoan,
    ma_so_sinh_vien,
    ho_ten,
    lop,
    ma_nganh,
    nam_nhap_hoc
)
VALUES
(
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'sv001'),
    'SV001', 'Nguyen Van An', 'CNTT01', 'CNTT', 2024
),
(
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'sv002'),
    'SV002', 'Tran Thi Binh', 'KT01', 'KT', 2025
),
(
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'sv003'),
    'SV003', 'Le Van Cuong', 'QTKD01', 'QTKD', 2026
);

-- BẢNG DỮ LIỆU HỌC KỲ
INSERT INTO coursereg.hoc_ky (
    ky_hieu_hoc_ky,
    ten_hoc_ky,
    nam_hoc,
    so_thu_tu_hoc_ky,
    ngay_bat_dau,
    ngay_ket_thuc
)
VALUES
(
    'HK1-2026-2027',
    'Học kỳ 1',
    '2026-2027',
    1,
    '2026-09-14',
    '2026-12-27'
),
(
    'HK2-2026-2027',
    'Học kỳ 2',
    '2026-2027',
    2,
    '2027-02-15',
    '2027-05-30'
),
(
    'HK3-2026-2027',
    'Học kỳ hè',
    '2026-2027',
    3,
    '2027-06-21',
    '2027-08-31'
);

-- BẢNG DỮ LIỆU ĐỢT ĐĂNG KÝ
INSERT INTO coursereg.dot_dang_ky (
    ma_hoc_ky,
    ten_dot_dang_ky,
    so_thu_tu_dot,
    thoi_gian_mo,
    thoi_gian_dong,
    trang_thai
)
VALUES
-- HỌC KỲ 1
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'),
    'Đợt 1 - Học kỳ 1',
    1,
    '2026-08-01 07:00:00+07',
    '2026-08-05 23:59:59+07',
    'DA_DONG'
),
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'),
    'Đợt 2 - Học kỳ 1',
    2,
    '2026-08-26 07:00:00+07',
    '2026-08-30 23:59:59+07',
    'DA_DONG'
),
-- HỌC KỲ 2
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'),
    'Đợt 1 - Học kỳ 2',
    1,
    '2027-01-01 07:00:00+07',
    '2027-01-05 23:59:59+07',
    'CHUA_MO'
),
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'),
    'Đợt 2 - Học kỳ 2',
    2,
    '2027-01-26 07:00:00+07',
    '2027-01-30 23:59:59+07',
    'CHUA_MO'
),
-- HỌC KỲ 3
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'),
    'Đợt 1 - Học kỳ 3',
    1,
    '2027-05-01 07:00:00+07',
    '2027-05-05 23:59:59+07',
    'CHUA_MO'
),
(
    (SELECT ma_hoc_ky FROM coursereg.hoc_ky
     WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'),
    'Đợt 2 - Học kỳ 3',
    2,
    '2027-05-26 07:00:00+07',
    '2027-05-30 23:59:59+07',
    'CHUA_MO'
);

-- BẢNG DỮ LIỆU MÔN HỌC
INSERT INTO coursereg.mon_hoc (
    ma_mon_hoc,
    ten_mon_hoc,
    so_tin_chi,
    khoa
)
VALUES

-- NGÀNH CÔNG NGHỆ THÔNG TIN
('IN4012N', 'Lập trình căn bản', 3, 'CNTT'),
('IN4107', 'Cơ sở dữ liệu', 3, 'CNTT'),
('IN4121', 'Lập trình hướng đối tượng', 3, 'CNTT'),
('IN4229', 'Phân tích và thiết kế hệ thống thông tin', 2, 'CNTT'),
('IN4304', 'Lập trình Python và ứng dụng', 3, 'CNTT'),
('IN4002', 'Cấu trúc dữ liệu và Giải thuật', 3, 'CNTT'),

-- NGÀNH KẾ TOÁN
('EC4006', 'Nguyên lý kế toán', 3, 'KT'),
('EC4112', 'Thuế', 3, 'KT'),
('EC4101', 'Kế toán quản trị 1', 3, 'KT'),
('EC4154N', 'Phân tích báo cáo tài chính', 3, 'KT'),
('EC4211', 'Kế toán chi phí', 3, 'KT'),

-- NGÀNH QUẢN TRỊ KINH DOANH
('EC4001', 'Kinh tế vi mô', 3, 'QTKD'),
('EC4002', 'Kinh tế vĩ mô', 3, 'QTKD'),
('EC4009', 'Quản trị học', 3, 'QTKD'),
('EC4005', 'Marketing căn bản', 3, 'QTKD'),
('EC4232', 'Quản trị marketing', 3, 'QTKD'),

-- NGÀNH NGÔN NGỮ ANH
('EN4248', 'Kỹ năng ngôn ngữ Anh 1', 4, 'NNT'),
('EN4217', 'Ngữ âm thực hành', 2, 'NNT'),
('EN4249', 'Kỹ năng ngôn ngữ Anh 2', 4, 'NNT'),
('EN4252', 'Dẫn luận ngôn ngữ', 3, 'NNT'),
('EN4218P', 'Ngữ pháp học', 3, 'NNT');


-- BẢNG DỮ LIỆU NGÀNH - MÔN HỌC
INSERT INTO coursereg.nganh_mon_hoc (
    ma_nganh,
    ma_mon_hoc
)
VALUES

-- NGÀNH CÔNG NGHỆ THÔNG TIN
('CNTT', 'IN4012N'),
('CNTT', 'IN4107'),
('CNTT', 'IN4121'),
('CNTT', 'IN4229'),
('CNTT', 'IN4304'),
('CNTT', 'IN4002'),

-- NGÀNH KẾ TOÁN
('KT', 'EC4006'),
('KT', 'EC4112'),
('KT', 'EC4101'),
('KT', 'EC4154N'),
('KT', 'EC4211'),

-- NGÀNH QUẢN TRỊ KINH DOANH
('QTKD', 'EC4001'),
('QTKD', 'EC4002'),
('QTKD', 'EC4009'),
('QTKD', 'EC4005'),
('QTKD', 'EC4232'),

-- NGÀNH NGÔN NGỮ ANH
('NNT', 'EN4248'),
('NNT', 'EN4217'),
('NNT', 'EN4249'),
('NNT', 'EN4252'),
('NNT', 'EN4218P');


-- BẢNG DỮ LIỆU MÔN TIÊN QUYẾT
INSERT INTO coursereg.mon_tien_quyet (
    ma_mon_hoc,
    ma_mon_tien_quyet
)
VALUES

-- NGÀNH CÔNG NGHỆ THÔNG TIN
('IN4002', 'IN4012N'),
('IN4121', 'IN4002'),
('IN4229', 'IN4107'),
('IN4304', 'IN4121'),

-- NGÀNH QUẢN TRỊ KINH DOANH
('EC4002', 'EC4001'),
('EC4232', 'EC4009'),

-- NGÀNH NGÔN NGỮ ANH
('EN4249', 'EN4248'),
('EN4218P', 'EN4252');


-- BẢNG DỮ LIỆU LỚP HỌC PHẦN
INSERT INTO coursereg.lop_hoc_phan (
    ma_mon_hoc,
    ma_hoc_ky,
    ma_lop,
    ten_giang_vien,
    si_so_toi_da,
    trang_thai
)
VALUES

-- HỌC KỲ 1
('IN4012N', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'IN4012N-HK1-A', 'Nguyen Van Minh', 40, 'DA_DONG'),
('IN4107', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'IN4107-HK1-A', 'Tran Van Nam', 40, 'DA_DONG'),
('EC4006', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EC4006-HK1-A', 'Le Thi Hoa', 40, 'DA_DONG'),
('EC4112', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EC4112-HK1-A', 'Pham Thi Lan', 40, 'DA_DONG'),
('EC4001', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EC4001-HK1-A', 'Nguyen Van An', 40, 'DA_DONG'),
('EC4009', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EC4009-HK1-A', 'Tran Van Hung', 40, 'DA_DONG'),
('EC4005', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EC4005-HK1-A', 'Le Thi Mai', 40, 'DA_DONG'),
('EN4248', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EN4248-HK1-A', 'Nguyen Thi Hoa', 40, 'DA_DONG'),
('EN4217', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK1-2026-2027'), 'EN4217-HK1-A', 'Pham Van Tuan', 40, 'DA_DONG'),

-- HỌC KỲ 2
('IN4002', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'IN4002-HK2-A', 'Nguyen Van Minh', 40, 'DANG_MO'),
('IN4107', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'IN4107-HK2-A', 'Tran Van Nam', 40, 'DANG_MO'),
('EC4101', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EC4101-HK2-A', 'Le Thi Hoa', 40, 'DANG_MO'),
('EC4112', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EC4112-HK2-A', 'Pham Thi Lan', 40, 'DANG_MO'),
('EC4002', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EC4002-HK2-A', 'Nguyen Van An', 40, 'DANG_MO'),
('EC4232', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EC4232-HK2-A', 'Tran Van Hung', 40, 'DANG_MO'),
('EC4009', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EC4009-HK2-A', 'Le Thi Mai', 40, 'DANG_MO'),
('EN4249', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EN4249-HK2-A', 'Nguyen Thi Hoa', 40, 'DANG_MO'),
('EN4252', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK2-2026-2027'), 'EN4252-HK2-A', 'Pham Van Tuan', 40, 'DANG_MO'),

-- HỌC KỲ 3
('IN4121', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'IN4121-HK3-A', 'Nguyen Van Minh', 40, 'DANG_MO'),
('IN4229', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'IN4229-HK3-A', 'Tran Van Nam', 40, 'DANG_MO'),
('IN4304', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'IN4304-HK3-A', 'Le Van Thanh', 40, 'DANG_MO'),
('EC4154N', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'EC4154N-HK3-A', 'Le Thi Hoa', 40, 'DANG_MO'),
('EC4211', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'EC4211-HK3-A', 'Pham Thi Lan', 40, 'DANG_MO'),
('EN4218P', (SELECT ma_hoc_ky FROM coursereg.hoc_ky WHERE ky_hieu_hoc_ky = 'HK3-2026-2027'), 'EN4218P-HK3-A', 'Nguyen Thi Hoa', 40, 'DANG_MO');

-- BẢNG DỮ LIỆU LỊCH HỌC
INSERT INTO coursereg.lich_hoc (
    ma_lop_hoc_phan,
    thu_trong_tuan,
    tiet_bat_dau,
    tiet_ket_thuc,
    tuan_bat_dau,
    tuan_ket_thuc,
    phong_hoc
)
SELECT
    l.ma_lop_hoc_phan,
    v.thu,
    v.tiet_bd,
    v.tiet_kt,
    v.tuan_bd,
    v.tuan_kt,
    v.phong
FROM (
    VALUES

    -- HỌC KỲ 1
    ('IN4012N-HK1-A', 2, 1, 3, 1, 15, 'A101'),
    ('IN4107-HK1-A', 3, 1, 3, 1, 15, 'A102'),
    ('EC4006-HK1-A', 2, 1, 3, 1, 15, 'B101'),
    ('EC4112-HK1-A', 3, 1, 3, 1, 15, 'B102'),
    ('EC4001-HK1-A', 2, 1, 3, 1, 15, 'C101'),
    ('EC4009-HK1-A', 3, 1, 3, 1, 15, 'C102'),
    ('EC4005-HK1-A', 4, 1, 3, 1, 15, 'C103'),
    ('EN4248-HK1-A', 2, 1, 3, 1, 15, 'D101'),
    ('EN4217-HK1-A', 3, 1, 2, 1, 15, 'D102'),

    -- HỌC KỲ 2
    ('IN4002-HK2-A', 2, 1, 3, 1, 15, 'A101'),
    ('IN4107-HK2-A', 3, 1, 3, 1, 15, 'A102'),
    ('EC4101-HK2-A', 2, 1, 3, 1, 15, 'B101'),
    ('EC4112-HK2-A', 3, 1, 3, 1, 15, 'B102'),
    ('EC4002-HK2-A', 2, 1, 3, 1, 15, 'C101'),
    ('EC4232-HK2-A', 3, 1, 3, 1, 15, 'C102'),
    ('EC4009-HK2-A', 4, 1, 3, 1, 15, 'C103'),
    ('EN4249-HK2-A', 2, 1, 3, 1, 15, 'D101'),
    ('EN4252-HK2-A', 3, 1, 3, 1, 15, 'D102'),

    -- HỌC KỲ 3
    ('IN4121-HK3-A', 2, 1, 3, 1, 10, 'A101'),
    ('IN4229-HK3-A', 3, 1, 3, 1, 10, 'A102'),
    ('IN4304-HK3-A', 4, 1, 3, 1, 10, 'A103'),
    ('EC4154N-HK3-A', 2, 1, 3, 1, 10, 'B101'),
    ('EC4211-HK3-A', 3, 1, 3, 1, 10, 'B102'),
    ('EN4218P-HK3-A', 2, 1, 3, 1, 10, 'D101')

) AS v(ma_lop, thu, tiet_bd, tiet_kt, tuan_bd, tuan_kt, phong)
JOIN coursereg.lop_hoc_phan l
    ON l.ma_lop = v.ma_lop;


-- BẢNG DỮ LIỆU KẾT QUẢ HỌC TẬP
INSERT INTO coursereg.ket_qua_hoc_tap (
    ma_sinh_vien,
    ma_mon_hoc,
    ma_hoc_ky,
    ket_qua,
    ngay_hoan_thanh
)
SELECT
    sv.ma_sinh_vien,
    mh.ma_mon_hoc,
    hk.ma_hoc_ky,
    v.ket_qua,
    v.ngay_hoan_thanh
FROM (
    VALUES
    ('SV001', 'IN4012N', 'HK1-2026-2027', 'DAT', DATE '2026-12-10'),
    ('SV001', 'IN4107', 'HK1-2026-2027', 'CHUA_DAT', DATE '2026-12-10'),

    ('SV002', 'EC4006', 'HK1-2026-2027', 'DAT', DATE '2026-12-10'),
    ('SV002', 'EC4112', 'HK1-2026-2027', 'CHUA_DAT', DATE '2026-12-10'),

    ('SV003', 'EC4001', 'HK1-2026-2027', 'DAT', DATE '2026-12-10'),
    ('SV003', 'EC4009', 'HK1-2026-2027', 'DAT', DATE '2026-12-10'),
    ('SV003', 'EC4005', 'HK1-2026-2027', 'DANG_HOC', NULL::DATE)

) AS v(ma_sv, ma_mon, ky_hieu, ket_qua, ngay_hoan_thanh)
JOIN coursereg.sinh_vien sv
    ON sv.ma_so_sinh_vien = v.ma_sv
JOIN coursereg.mon_hoc mh
    ON mh.ma_mon_hoc = v.ma_mon
JOIN coursereg.hoc_ky hk
    ON hk.ky_hieu_hoc_ky = v.ky_hieu;


-- BẢNG DỮ LIỆU PHIẾU ĐĂNG KÝ
INSERT INTO coursereg.phieu_dang_ky (
    ma_sinh_vien,
    ma_dot_dang_ky,
    so_phieu,
    trang_thai,
    ma_bam_qr,
    qr_het_han_luc,
    ngay_nop,
    ngay_tao,
    ngay_cap_nhat
)
VALUES
(
    (SELECT ma_sinh_vien FROM coursereg.sinh_vien WHERE ma_so_sinh_vien = 'SV001'),
    (SELECT ma_dot_dang_ky FROM coursereg.dot_dang_ky
     WHERE ten_dot_dang_ky = 'Đợt 1 - Học kỳ 2'),
    'PDK-HK2-SV001',
    'DA_DANG_KY',
    REPEAT('a', 64),
    '2027-02-15 23:59:59+07',
    '2027-01-02 08:00:00+07',
    '2027-01-01 08:00:00+07',
    '2027-01-02 08:00:00+07'
),
(
    (SELECT ma_sinh_vien FROM coursereg.sinh_vien WHERE ma_so_sinh_vien = 'SV002'),
    (SELECT ma_dot_dang_ky FROM coursereg.dot_dang_ky
     WHERE ten_dot_dang_ky = 'Đợt 1 - Học kỳ 2'),
    'PDK-HK2-SV002',
    'DA_DANG_KY',
    REPEAT('b', 64),
    '2027-02-15 23:59:59+07',
    '2027-01-02 09:00:00+07',
    '2027-01-01 09:00:00+07',
    '2027-01-02 09:00:00+07'
),
(
    (SELECT ma_sinh_vien FROM coursereg.sinh_vien WHERE ma_so_sinh_vien = 'SV003'),
    (SELECT ma_dot_dang_ky FROM coursereg.dot_dang_ky
     WHERE ten_dot_dang_ky = 'Đợt 1 - Học kỳ 2'),
    'PDK-HK2-SV003',
    'DA_DANG_KY',
    REPEAT('c', 64),
    '2027-02-15 23:59:59+07',
    '2027-01-02 10:00:00+07',
    '2027-01-01 10:00:00+07',
    '2027-01-02 10:00:00+07'
);


-- BẢNG DỮ LIỆU CHI TIẾT PHIẾU ĐĂNG KÝ
INSERT INTO coursereg.chi_tiet_phieu_dang_ky (
    ma_phieu,
    ma_lop_hoc_phan,
    ma_mon_hoc,
    loai_dang_ky
)
VALUES

-- SINH VIÊN SV001 - CNTT
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV001'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'IN4002-HK2-A'),
    'IN4002',
    'HOC_MOI'
),
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV001'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'IN4107-HK2-A'),
    'IN4107',
    'HOC_LAI'
),

-- SINH VIÊN SV002 - KẾ TOÁN
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV002'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'EC4101-HK2-A'),
    'EC4101',
    'HOC_MOI'
),
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV002'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'EC4112-HK2-A'),
    'EC4112',
    'HOC_LAI'
),

-- SINH VIÊN SV003 - QUẢN TRỊ KINH DOANH
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV003'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'EC4232-HK2-A'),
    'EC4232',
    'HOC_MOI'
),
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV003'),
    (SELECT ma_lop_hoc_phan FROM coursereg.lop_hoc_phan WHERE ma_lop = 'EC4009-HK2-A'),
    'EC4009',
    'HOC_CAI_THIEN'
);


-- BẢNG DỮ LIỆU LỊCH SỬ XÁC THỰC QR
INSERT INTO coursereg.lich_su_xac_thuc_qr (
    ma_phieu,
    ma_tai_khoan_xac_thuc,
    ket_qua_xac_thuc,
    thoi_gian_xac_thuc,
    ghi_chu
)
VALUES

-- XÁC THỰC PHIẾU SV001
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV001'),
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'admin'),
    'HOP_LE',
    '2027-01-02 08:30:00+07',
    'Mã QR hợp lệ, phiếu đăng ký đã được xác nhận'
),

-- XÁC THỰC PHIẾU SV002
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV002'),
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'admin'),
    'KHONG_HOP_LE',
    '2027-01-02 09:30:00+07',
    'Mã QR không hợp lệ'
),
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV002'),
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'admin'),
    'HOP_LE',
    '2027-01-02 09:35:00+07',
    'Xác thực lại thành công'
),

-- XÁC THỰC PHIẾU SV003
(
    (SELECT ma_phieu FROM coursereg.phieu_dang_ky WHERE so_phieu = 'PDK-HK2-SV003'),
    (SELECT ma_tai_khoan FROM coursereg.tai_khoan WHERE ten_dang_nhap = 'admin'),
    'HOP_LE',
    '2027-01-02 10:30:00+07',
    'Mã QR hợp lệ, phiếu đăng ký đã được xác nhận'
);
