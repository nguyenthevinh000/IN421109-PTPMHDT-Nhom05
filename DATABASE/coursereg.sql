-- Bảng Tài Khoản 
SET search_path TO coursereg, public;

CREATE TABLE tai_khoan (
    ma_tai_khoan UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    ten_dang_nhap VARCHAR(50) NOT NULL UNIQUE,

    email VARCHAR(120) NOT NULL UNIQUE,

    mat_khau_ma_hoa VARCHAR(255) NOT NULL,

    vai_tro VARCHAR(20) NOT NULL
    CHECK (vai_tro IN (
        'QUAN_TRI_VIEN',
        'SINH_VIEN'
    )),
	
    dang_hoat_dong BOOLEAN DEFAULT TRUE,

    ngay_tao TIMESTAMPTZ DEFAULT NOW()
);

-- Bảng Sinh Viên 
SET search_path TO coursereg, public;

CREATE TABLE sinh_vien (
    ma_sinh_vien UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    ma_tai_khoan UUID NOT NULL UNIQUE
        REFERENCES tai_khoan(ma_tai_khoan),

    ma_so_sinh_vien VARCHAR(20) NOT NULL UNIQUE,

    ho_ten VARCHAR(120) NOT NULL,

    lop VARCHAR(50),

    nganh_hoc VARCHAR(100),

    nam_nhap_hoc SMALLINT,

    trang_thai VARCHAR(20) DEFAULT 'DANG_HOC'
    CHECK (trang_thai IN (
        'DANG_HOC',
        'TAM_NGUNG',
        'DA_TOT_NGHIEP'
    )),

    ngay_tao TIMESTAMPTZ DEFAULT NOW()
);

-- Bảng Học Kỳ 
CREATE TABLE hoc_ky (
    ma_hoc_ky UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    ky_hieu_hoc_ky VARCHAR(20) NOT NULL UNIQUE,

    ten_hoc_ky VARCHAR(100) NOT NULL,

    nam_hoc VARCHAR(9) NOT NULL,

    so_thu_tu_hoc_ky SMALLINT NOT NULL
        CHECK (so_thu_tu_hoc_ky BETWEEN 1 AND 3),

    ngay_bat_dau DATE NOT NULL,

    ngay_ket_thuc DATE NOT NULL,

    CHECK (ngay_bat_dau < ngay_ket_thuc),

    UNIQUE (nam_hoc, so_thu_tu_hoc_ky)
);

-- Bảng Đợt Đăng Ký
SET search_path TO coursereg, public;

CREATE TABLE dot_dang_ky (
    ma_dot_dang_ky UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    ma_hoc_ky UUID NOT NULL
        REFERENCES hoc_ky(ma_hoc_ky),

    ten_dot_dang_ky VARCHAR(100) NOT NULL,

    so_thu_tu_dot SMALLINT NOT NULL
        CHECK (so_thu_tu_dot BETWEEN 1 AND 2),

    thoi_gian_mo TIMESTAMPTZ NOT NULL,

    thoi_gian_dong TIMESTAMPTZ NOT NULL,

    trang_thai VARCHAR(20) DEFAULT 'CHUA_MO'
        CHECK (trang_thai IN (
            'CHUA_MO',
            'DANG_MO',
            'DA_DONG'
        )),

    ngay_tao TIMESTAMPTZ DEFAULT NOW(),

    CHECK (thoi_gian_mo < thoi_gian_dong),

    UNIQUE (ma_hoc_ky, so_thu_tu_dot)
);

-- Bảng Môn Học
SET search_path TO coursereg, public;

CREATE TABLE mon_hoc (
    ma_mon_hoc VARCHAR(20) PRIMARY KEY,

    ten_mon_hoc VARCHAR(150) NOT NULL,

    so_tin_chi SMALLINT NOT NULL
        CHECK (so_tin_chi BETWEEN 1 AND 10),

    khoa VARCHAR(100),

    mo_ta TEXT,

    dang_hoat_dong BOOLEAN DEFAULT TRUE,

    ngay_tao TIMESTAMPTZ DEFAULT NOW()
);

-- Bảng Môn Tiên Quyết
SET search_path TO coursereg, public;

CREATE TABLE mon_tien_quyet (
    ma_mon_hoc VARCHAR(20) NOT NULL
        REFERENCES mon_hoc(ma_mon_hoc) ON DELETE CASCADE,

    ma_mon_tien_quyet VARCHAR(20) NOT NULL
        REFERENCES mon_hoc(ma_mon_hoc),

    PRIMARY KEY (ma_mon_hoc, ma_mon_tien_quyet),

    CHECK (ma_mon_hoc <> ma_mon_tien_quyet)
);

-- Bảng Lớp Học Phần
SET search_path TO coursereg, public;

CREATE TABLE lop_hoc_phan (
    ma_lop_hoc_phan UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    ma_mon_hoc VARCHAR(20) NOT NULL
        REFERENCES mon_hoc(ma_mon_hoc),

    ma_hoc_ky UUID NOT NULL
        REFERENCES hoc_ky(ma_hoc_ky),

    ma_lop VARCHAR(30) NOT NULL,

    ten_giang_vien VARCHAR(120),

    si_so_toi_da INTEGER NOT NULL
        CHECK (si_so_toi_da > 0),

    trang_thai VARCHAR(20) DEFAULT 'DANG_MO'
        CHECK (trang_thai IN (
            'DANG_MO',
            'DA_DONG',
            'DA_HUY'
        )),

    ngay_tao TIMESTAMPTZ DEFAULT NOW(),

    UNIQUE (ma_hoc_ky, ma_lop),

    UNIQUE (ma_lop_hoc_phan, ma_mon_hoc)
);

-- Bảng Li