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
(1, 1, 'Ворсин Петр Евгеньевич', '94d5ous@gmail.com', '2c09d9d88e42bbe97599c6ba1ec2aed9', '35f7275c194821b05f6e5db5f10e85e39097d417c53c46f70c179f3d0272f558'),
(2, 1, 'Старикова Елена Павловна', 'uth4iz@mail.com', 'e7c0e83872ff9a7f3f6722477a88ee4f', '9f89059962f94eb3daa63a2bd87f42c348199dcc8e672627f9ba934fb2bde697'),
(3, 1, 'Одинцов Серафим Артёмович', 'yzls62@outlook.com', 'ed89e253605e7a3a16db79ccba315c76', '51610d0071918c69a06d2aac6a4670f7964b85f10294b234d2361843c726828d'),
(4, 2, 'Степанов Михаил Артёмович', '1diph5e@tutanota.com', 'f0628c0ee23661c1641c1775056ef4c0', '73957ce6618b6541decabedc44dd5347ece9e30185c3dfcc3d3c498a5bf27548'),
(5, 2, 'Ворсин Петр Евгеньевич', 'tjde7c@yahoo.com', 'bd8da4daa7a7160674722fcd58e944ef', '9dadfaa727744bd26636f7fd872dff1d6c6d43a44fc6e6dbabaace31edd484fa'),
(6, 2, 'Старикова Елена Павловна', 'wpmrc3do@tutanota.com', '17021c1dce0148c016e12360db6c476a', 'a5f57e9995f11c3f489ef9a934750e15a8c7522eac16518536029bfd450f94bb'),
(7, 3, 'Михайлюк Анна Вячеславовна', '5d4zbu@tutanota.com', 'f2cd15a39e8ae468ac9c9865df4ad9f4', 'ecdd6b1015505fc1da6f5743e5f5c9b4bf7b5900116901bae11b658cdac8cdbb'),
(8, 3, 'Ситдикова Елена Анатольевна', 'ptec8ym@yahoo.com', 'cd5934563ddfe7918fb50d7b303b0f5a', '7699e14ba4cad5232cea886928c94f83bc6e8cf1cd7a50ca6b5bef1a35a5f76b'),
(9, 3, 'Никифорова Весения Николаевна', '1qz4kw@mail.com', '51d4d60a72d53058eb8c048bee41c8a1', '642775e11c2c5763bb9c14dd63e6d01c7f0b61f2c7daf3a4bee4a398fe88e7e9'),
(10, 3, 'Сазонов Руслан Германович', '4np6se@mail.com', '76c8ac13743bb9863ed490194e354cec', '26b1948b20eb66c89caf5219f6d33247481e213f8414a79f8fea55fa74725225');

INSERT INTO units VALUES
(1, 'шт.');

INSERT INTO suppliers VALUES
(1, 'М500'),
(2, 'Изостронг'),
(3, 'Knauf'),
(4, 'MixMaster'),
(5, 'ЛСР'),
(6, 'ВОЛМА'),
(7, 'Vinylon'),
(8, 'Павловский завод'),
(9, 'Weber'),
(10, 'Hesler'),
(11, 'Armero'),
(12, 'Wenzo Roma'),
(13, 'KILIMGRIN'),
(14, 'Исток'),
(15, 'RUIZ'),
(16, 'Husqvarna'),
(17, 'Delta');

INSERT INTO manufacturers VALUES
(1, 'М500'),
(2, 'Изостронг'),
(3, 'Knauf'),
(4, 'MixMaster'),
(5, 'ЛСР'),
(6, 'ВОЛМА'),
(7, 'Vinylon'),
(8, 'Павловский завод'),
(9, 'Weber'),
(10, 'Hesler'),
(11, 'Armero'),
(12, 'Wenzo Roma'),
(13, 'KILIMGRIN'),
(14, 'Исток'),
(15, 'RUIZ'),
(16, 'Husqvarna'),
(17, 'Delta');

INSERT INTO categories VALUES
(1, 'Общестроительные материалы'),
(2, 'Стеновые и фасадные материалы'),
(3, 'Сухие строительные смеси и гидроизоляция'),
(4, 'Ручной инструмент'),
(5, 'Защита лица, глаз, головы');

INSERT INTO products VALUES
(1, 'PMEZMH', 'Цемент', 1, 44000, 1, 1, 1, 800, 34, 'Цемент Евроцемент М500 Д0 ЦЕМ I 42,5 50 кг', 'products/pmezmh.jpg'),
(2, 'BPV4MM', 'Пленка техническая', 1, 800, 2, 2, 1, 800, 2, 'Пленка техническая полиэтиленовая Изостронг 60 мк 3 м рукав 1,5 м, пог.м', 'products/bpv4mm.jpg'),
(3, 'JVL42J', 'Пленка техническая', 1, 1300, 2, 2, 1, 400, 34, 'Пленка техническая полиэтиленовая Изостронг 100 мк 3 м рукав 1,5 м, пог.м', 'products/jvl42j.jpg'),
(4, 'F895RB', 'Песок строительный', 1, 10200, 3, 3, 1, 600, 7, 'Песок строительный 50 кг', 'products/f895rb.jpg'),
(5, '3XBOTN', 'Керамзит фракция', 1, 11000, 4, 4, 1, 500, 21, 'Керамзит фракция 10-20 мм 0,05 куб.м', 'products/3xbotn.jpg'),
(6, '3L7RCZ', 'Газобетон', 1, 740000, 5, 5, 2, 200, 20, 'Газобетон ЛСР 100х250х625 мм D400', 'products/3l7rcz.jpg'),
(7, 'S72AM3', 'Пазогребневая плита', 1, 50000, 6, 6, 2, 500, 35, 'Пазогребневая плита ВОЛМА Гидро 667х500х80 мм полнотелая', 'products/s72am3.jpg'),
(8, '2G3280', 'Угол наружный', 1, 79500, 7, 7, 2, 900, 20, 'Угол наружный Vinylon 3050 мм серо-голубой', 'products/2g3280.jpg'),
(9, 'MIO8YV', 'Кирпич', 1, 3000, 6, 6, 2, 900, 31, 'Кирпич рядовой Боровичи полнотелый М150 250х120х65 мм 1NF', 'products/mio8yv.jpg'),
(10, 'UER2QD', 'Скоба для пазогребневой плиты', 1, 2500, 3, 3, 2, 800, 27, 'Скоба для пазогребневой плиты Knauf С1 120х100 мм', 'products/uer2qd.jpg'),
(11, 'ZR70B4', 'Кирпич', 1, 1600, 8, 8, 2, 300, 0, 'Кирпич рядовой силикатный Павловский завод полнотелый М200 250х120х65 мм 1NF', NULL),
(12, 'LPDDM4', 'Штукатурка гипсовая', 1, 50000, 3, 3, 3, 600, 38, 'Штукатурка гипсовая Knauf Ротбанд 30 кг', NULL),
(13, 'LQ48MW', 'Штукатурка гипсовая', 1, 46200, 9, 9, 3, 600, 33, 'Штукатурка гипсовая Knauf МП-75 машинная 30 кг', NULL),
(14, 'O43COU', 'Шпаклевка', 1, 75000, 6, 6, 3, 100, 16, 'Шпаклевка полимерная Weber.vetonit LR + для сухих помещений белая 20 кг', NULL),
(15, 'M26EXW', 'Клей для плитки, керамогранита и камня', 1, 34000, 3, 3, 3, 800, 0, 'Клей для плитки, керамогранита и камня Крепс Усиленный серый (класс С1) 25 кг', NULL),
(16, 'K0YACK', 'Смесь цементно-песчаная', 1, 16000, 4, 4, 3, 800, 19, 'Смесь цементно-песчаная (ЦПС) 300 по ТУ MixMaster Универсал 25 кг', NULL),
(17, 'ASPXSG', 'Ровнитель', 1, 71100, 9, 9, 3, 1000, 20, 'Ровнитель (наливной пол) финишный Weber.vetonit 4100 самовыравнивающийся высокопрочный 20 кг', NULL),
(18, 'ZKQ5FF', 'Лезвие для ножа', 1, 6500, 10, 10, 4, 600, 6, 'Лезвие для ножа Hesler 18 мм прямое (10 шт.)', NULL),
(19, '4WZEOT', 'Лезвие для ножа', 1, 11000, 11, 11, 4, 600, 17, 'Лезвие для ножа Armero 18 мм прямое (10 шт.)', NULL),
(20, '4JR1HN', 'Шпатель', 1, 2600, 10, 10, 4, 600, 7, 'Шпатель малярный 100 мм с пластиковой ручкой', NULL),
(21, 'Z3XFSP', 'Нож строительный', 1, 6300, 10, 10, 4, 800, 5, 'Нож строительный Hesler 18 мм с ломающимся лезвием пластиковый корпус', NULL),
(22, 'I6MH89', 'Валик', 1, 32600, 12, 12, 4, 1200, 3, 'Валик Wenzo Roma полиакрил 250 мм ворс 18 мм для красок грунтов и антисептиков на водной основе с рукояткой', NULL),
(23, '83M5ME', 'Кисть', 1, 12200, 11, 11, 4, 900, 26, 'Кисть плоская смешанная щетина 100х12 мм для красок и антисептиков на водной основе', NULL),
(24, '61PGH3', 'Очки защитные', 1, 18400, 13, 13, 5, 600, 25, 'Очки защитные Delta Plus KILIMANDJARO (KILIMGRIN) открытые с прозрачными линзами', NULL),
(25, 'GN6ICZ', 'Каска защитная', 1, 15400, 14, 14, 5, 1500, 8, 'Каска защитная Исток (КАС001О) оранжевая', NULL),
(26, 'Z3LO0U', 'Очки защитные', 1, 22800, 15, 15, 5, 900, 11, 'Очки защитные Delta Plus RUIZ (RUIZ1VI) закрытые с прозрачными линзами', NULL),
(27, 'QHNOKR', 'Маска защитная', 1, 25100, 14, 14, 5, 200, 22, 'Маска защитная Исток (ЩИТ001) ударопрочная и термостойкая', NULL),
(28, 'EQ6RKO', 'Подшлемник', 1, 3600, 16, 16, 5, 1700, 22, 'Подшлемник для каски одноразовый', NULL),
(29, '81F1WG', 'Каска защитная', 1, 150000, 17, 17, 5, 200, 13, 'Каска защитная Delta Plus BASEBALL DIAMOND V UP (DIAM5UPBCFLBS) белая', NULL),
(30, '0YGHZ7', 'Очки защитные', 1, 70000, 16, 16, 5, 900, 36, 'Очки защитные Husqvarna Clear (5449638-01) открытые с прозрачными линзами', NULL);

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
(1, 'Завершен'),
(2, 'Новый');

INSERT INTO orders VALUES
(1, '2025-02-27', '2025-04-20', 1, 7, '901', 1),
(2, '2024-09-28', '2025-04-21', 11, 8, '902', 1),
(3, '2025-03-21', '2025-04-22', 2, 9, '903', 1),
(4, '2025-02-20', '2025-04-23', 11, 10, '904', 1),
(5, '2025-03-17', '2025-04-24', 2, 7, '905', 1),
(6, '2025-03-01', '2025-04-25', 15, 8, '906', 1),
(7, '2025-02-28', '2025-04-26', 3, 9, '907', 1),
(8, '2025-03-31', '2025-04-27', 19, 10, '908', 2),
(9, '2025-04-02', '2025-04-28', 5, 9, '909', 2),
(10, '2025-04-03', '2025-04-29', 19, 10, '910', 2);

INSERT INTO order_items VALUES
(1, 1, 2),
(1, 2, 2),
(2, 3, 1),
(2, 4, 1),
(3, 5, 10),
(3, 6, 10),
(4, 7, 5),
(4, 8, 4),
(5, 9, 2),
(5, 10, 2),
(6, 11, 1),
(6, 12, 1),
(7, 13, 10),
(7, 14, 10),
(8, 15, 5),
(8, 16, 4),
(9, 17, 5),
(9, 18, 1),
(10, 19, 5),
(10, 20, 5);

COMMIT;
