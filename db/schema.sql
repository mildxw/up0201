PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;

CREATE TABLE roles (
    id INTEGER PRIMARY KEY,
    name TEXT NOT NULL UNIQUE
);
CREATE TABLE users (
    id INTEGER PRIMARY KEY,
    role_id INTEGER NOT NULL REFERENCES roles(id),
    full_name TEXT NOT NULL,
    login TEXT NOT NULL COLLATE NOCASE UNIQUE,
    password_salt TEXT NOT NULL,
    password_hash TEXT NOT NULL
);
CREATE TABLE categories (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE);
CREATE TABLE manufacturers (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE);
CREATE TABLE suppliers (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE);
CREATE TABLE units (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE);
CREATE TABLE products (
    id INTEGER PRIMARY KEY,
    sku TEXT NOT NULL COLLATE NOCASE UNIQUE,
    name TEXT NOT NULL,
    unit_id INTEGER NOT NULL REFERENCES units(id),
    price_minor INTEGER NOT NULL CHECK (price_minor >= 0),
    supplier_id INTEGER NOT NULL REFERENCES suppliers(id),
    manufacturer_id INTEGER NOT NULL REFERENCES manufacturers(id),
    category_id INTEGER NOT NULL REFERENCES categories(id),
    discount_bp INTEGER NOT NULL CHECK (discount_bp BETWEEN 0 AND 10000),
    stock INTEGER NOT NULL CHECK (stock >= 0),
    description TEXT NOT NULL,
    image_path TEXT
);
CREATE TABLE pickup_points (id INTEGER PRIMARY KEY, address TEXT NOT NULL);
CREATE TABLE order_statuses (id INTEGER PRIMARY KEY, name TEXT NOT NULL UNIQUE);
CREATE TABLE orders (
    id INTEGER PRIMARY KEY,
    order_date TEXT NOT NULL CHECK (date(order_date, '+0 days') IS NOT NULL AND date(order_date, '+0 days') = order_date),
    pickup_date TEXT NOT NULL CHECK (date(pickup_date, '+0 days') IS NOT NULL AND date(pickup_date, '+0 days') = pickup_date),
    pickup_id INTEGER NOT NULL REFERENCES pickup_points(id),
    customer_id INTEGER REFERENCES users(id),
    pickup_code TEXT,
    status_id INTEGER NOT NULL REFERENCES order_statuses(id),
    CHECK (pickup_date >= order_date)
);
CREATE TABLE order_items (
    order_id INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    product_id INTEGER NOT NULL REFERENCES products(id) ON DELETE RESTRICT,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    PRIMARY KEY (order_id, product_id)
);
CREATE INDEX order_items_product_idx ON order_items(product_id);

INSERT INTO roles VALUES
(1, 'Администратор'),
(2, 'Менеджер'),
(3, 'Авторизованный клиент');

INSERT INTO users VALUES
(1, 1, 'Никифорова Весения Николаевна', '94d5ous@gmail.com', '098d324571cfcf82b34333aa3f934d09', 'bef2fe9d69a02065c52fff7db5830ef1dc44f98c867b84f25f0795b1bded2da2'),
(2, 1, 'Сазонов Руслан Германович', 'uth4iz@mail.com', '79baa9b2eeb7bb9f2e83de74df7e48f0', '3a3cf98532177e6f010d80d0e1ca99707c8ed2aa8b4582f7f3373bedbfc691b5'),
(3, 1, 'Одинцов Серафим Артёмович', '5d4zbu@tutanota.com', 'c2c313bd2609439a7479964948152141', '934b8cae403f61280b6087baadcbfcbcf57cdde3a2a8f5556b474a119dda09e2'),
(4, 2, 'Ситдикова Елена Анатольевна', 'ptec8ym@yahoo.com', '72b586e8014818129071e7ef8f098110', '815d7ee1b87aac9e6ad38b1a9ea8752fef64b6af752fe8079ad7c483810f0df5'),
(5, 2, 'Ворсин Петр Евгеньевич', '1qz4kw@mail.com', '75aa0c888d048ef67f158d6b82be59e8', 'd5b706d90f6227b114754cb7faa481eac2621fc1f2b3f58596cc68de66d67a74'),
(6, 2, 'Старикова Елена Павловна', '4np6se@mail.com', '1bb706c34eaca6061dbde7ce5a13df61', '1be714e1aa59e3774b325d22f6faf86ef8c20926007acc41f464d3b78fb069a7'),
(7, 3, 'Никифорова Анна Семеновна', 'yzls62@outlook.com', '8d25c5a1eaa8bcc03ae16bfd05dd4f16', 'a357b230d452de61ddb2407a6ae14cf995687864163f68adf19365a727bb1bc9'),
(8, 3, 'Стелина Евгения Петровна', '1diph5e@tutanota.com', '0eb7eccdedb417b015952f6f1cec6d9d', '8f5cdd896bc8f07958d901e1312696fc381a7986599f265ba14cef887019cdf3'),
(9, 3, 'Михайлюк Анна Вячеславовна', 'tjde7c@yahoo.com', '3a3e40093a5dab1d24fa6a5887ccce5d', 'e43877a8da582928587f7630714ebfc5ef803cff73d4193343b1c29d769fcabe'),
(10, 3, 'Степанов Михаил Артёмович', 'wpmrc3do@tutanota.com', 'efd651129377aad597029581307b356d', 'cae499f960b9d17883cc0d32750d98d786017221622ab6556fe7bc6bf87df806');

INSERT INTO units VALUES
(1, 'шт.');

INSERT INTO suppliers VALUES
(1, 'ВелоСтрана'),
(2, 'ЯндексМаркет'),
(3, 'Скилс'),
(4, 'ПерспективаГрупп'),
(5, 'kari');

INSERT INTO manufacturers VALUES
(1, 'Slash'),
(2, 'Shimano'),
(3, 'Skill bike'),
(4, 'NEXT'),
(5, 'Aero'),
(6, 'Fizard'),
(7, 'kari');

INSERT INTO categories VALUES
(1, 'Велосипед взрослый горный'),
(2, 'Велосипед городской подростковый'),
(3, 'Велосипед городской взрослый'),
(4, 'Велосипед детский горный'),
(5, 'Велосипед детский городской');

INSERT INTO products VALUES
(1, 'А112Т4', 'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 17" Черный (162-172 см)', 1, 1977500, 1, 1, 1, 3000, 15, 'Горный велосипед Slash Stream 27.5 (2025) – легкий и надежный компаньон для поездок по пересеченной местности. Мощные шатуны интенсивно передают усилия мышц на вал каретки.', 'products/1.jpg'),
(2, 'G843H5', 'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 19" Синий (172-182 см)', 1, 1979100, 1, 1, 1, 3000, 9, 'В комплектацию включены дисковые механические тормоза RPT DSC-310. Особый упор разработчики рамы данной модели сделали на увеличение прочности мест наибольшей нагрузки.', 'products/2.jpg'),
(3, 'D325D4', 'Велосипед городской подростковый серый', 1, 991900, 2, 2, 2, 500, 12, 'Городской подростковый велосипед - идеальный выбор для активного образа жизни!
Откройте для себя комфорт и свободу передвижения с нашим стильным городским велосипедом.', 'products/3.jpg'),
(4, 'S432T5', 'Велосипед Skill Bike 3051, городской, 21 скорость, сталь, 29" колеса, черно-красный', 1, 1644200, 3, 3, 3, 1500, 15, 'SKILL BIKE модель 3051 - горный велосипед на спицах, обеспечивающий уверенную и комфортную езду как по городским улицам, так и по горной местности.', 'products/4.jpg'),
(5, 'F325D4', 'Велосипед Skillbike 3052, горный, складной, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 1798500, 3, 3, 1, 1800, 50, 'SKILL BIKE модель 3052 - велосипед складной, предназначен для тех, кто ценит комфорт, стиль и максимальную мобильность. Горный велосипед легко помещается в багажник и идеально подходит для активных поездок в городской суете.', 'products/5.jpg'),
(6, 'G432G6', 'Велосипед Skill Bike 3053, горный, двухподвесный, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 1762100, 3, 3, 1, 2000, 0, 'SKILL BIKE модель 3053 - горный велосипед на литых дисках, имеет амортизаторы как на переднем, так и на заднем колесе.', 'products/6.jpg'),
(7, 'H542F5', 'Велосипед MILANO M300, горный, для взрослых, 26", 7 скоростей', 1, 1350900, 4, 4, 1, 400, 5, 'Горный велосипед MILANO M300 с диаметром колес 26 дюйма подойдет для подростков и взрослых, без усилий позволит преодолевать любые непроходимые каменистые поверхности и зоны бездорожья.', 'products/7.jpg'),
(8, 'C346F5', 'Горный велосипед скоростной, колёса 24", рама - 14", черно-красный', 1, 1521200, 4, 5, 4, 500, 4, 'Горный велосипед – это надежный и стильный выбор для любителей активного отдыха. Удобное седло из искусственной кожи и наличие подножки добавляют удобства во время поездок.', 'products/8.jpg'),
(9, 'F256G6', '26" Велосипед Fizard, 15" алюминий, дисковые тормоза, 21 скорость, серый', 1, 1512600, 4, 6, 4, 2500, 3, 'Горный велосипед Fizard — надёжный универсальный маунтинбайк для города и бездорожья.', 'products/9.jpg'),
(10, 'J532V5', 'Велосипед двухколесный детский 14 дюймов, со светящимися колесами, черный', 1, 641700, 5, 7, 5, 800, 6, 'Велосипед двухколесный детский 14 дюймов от Kari - это надежный и безопасный транспорт для вашего ребенка.', NULL);

INSERT INTO pickup_points VALUES
(1, '420151, г. Лесной, ул. Вишневая, 32'),
(2, '125061, г. Лесной, ул. Подгорная, 8'),
(3, '630370, г. Лесной, ул. Шоссейная, 24'),
(4, '400562, г. Лесной, ул. Зеленая, 32'),
(5, '614510, г. Лесной, ул. Маяковского, 47'),
(6, '410542, г. Лесной, ул. Светлая, 46'),
(7, '620839, г. Лесной, ул. Цветочная, 8'),
(8, '443890, г. Лесной, ул. Коммунистическая, 1'),
(9, '603379, г. Лесной, ул. Спортивная, 46'),
(10, '603721, г. Лесной, ул. Гоголя, 41'),
(11, '410172, г. Лесной, ул. Северная, 13'),
(12, '614611, г. Лесной, ул. Молодежная, 50'),
(13, '454311, г.Лесной, ул. Новая, 19'),
(14, '660007, г.Лесной, ул. Октябрьская, 19'),
(15, '603036, г. Лесной, ул. Садовая, 4'),
(16, '394060, г.Лесной, ул. Фрунзе, 43'),
(17, '410661, г. Лесной, ул. Школьная, 50'),
(18, '625590, г. Лесной, ул. Коммунистическая, 20'),
(19, '625683, г. Лесной, ул. 8 Марта'),
(20, '450983, г.Лесной, ул. Комсомольская, 26'),
(21, '394782, г. Лесной, ул. Чехова, 3'),
(22, '603002, г. Лесной, ул. Дзержинского, 28'),
(23, '450558, г. Лесной, ул. Набережная, 30'),
(24, '344288, г. Лесной, ул. Чехова, 1'),
(25, '614164, г.Лесной,  ул. Степная, 30'),
(26, '394242, г. Лесной, ул. Коммунистическая, 43'),
(27, '660540, г. Лесной, ул. Солнечная, 25'),
(28, '125837, г. Лесной, ул. Шоссейная, 40'),
(29, '125703, г. Лесной, ул. Партизанская, 49'),
(30, '625283, г. Лесной, ул. Победы, 46'),
(31, '614753, г. Лесной, ул. Полевая, 35'),
(32, '426030, г. Лесной, ул. Маяковского, 44'),
(33, '450375, г. Лесной ул. Клубная, 44'),
(34, '625560, г. Лесной, ул. Некрасова, 12'),
(35, '630201, г. Лесной, ул. Комсомольская, 17'),
(36, '190949, г. Лесной, ул. Мичурина, 26');

INSERT INTO order_statuses VALUES
(1, 'Новый'),
(2, 'Завершен');

INSERT INTO orders VALUES
(1, '2023-02-27', '2023-04-20', 1, 10, '901', 1),
(2, '2022-09-28', '2023-04-21', 11, 1, '902', 1),
(3, '2023-03-21', '2023-04-22', 2, 2, '903', 1),
(4, '2023-02-20', '2023-04-23', 11, 3, '904', 2),
(5, '2023-03-17', '2023-04-24', 2, 10, '905', 2),
(6, '2023-03-01', '2023-04-25', 15, 1, '906', 2),
(7, '2023-02-28', '2023-04-26', 3, 2, '907', 2),
(8, '2023-03-31', '2023-04-27', 19, 3, '908', 1),
(9, '2023-04-02', '2023-04-28', 5, 10, '909', 1),
(10, '2023-04-03', '2023-04-29', 19, 10, '910', 1);

INSERT INTO order_items VALUES
(1, 1, 2),
(1, 2, 2),
(2, 2, 1),
(2, 1, 1),
(3, 3, 10),
(3, 4, 10),
(4, 5, 5),
(4, 3, 4),
(5, 6, 20),
(5, 7, 20),
(6, 1, 2),
(6, 2, 2),
(7, 8, 3),
(7, 9, 3),
(8, 5, 1),
(8, 6, 1),
(9, 10, 5),
(9, 9, 1),
(10, 9, 5),
(10, 10, 5);

COMMIT;
