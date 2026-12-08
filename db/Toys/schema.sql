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
(1, 1, 'Ворсин Петр Евгеньевич', '94d5ous@gmail.com', 'd5fc09357b04ae8bd3365c57feafc603', '6fa6b66e335a22dc98d9328e525b1b8a75370c3f7be10299a3ec7db2c768fb12'),
(2, 1, 'Старикова Елена Павловна', 'uth4iz@mail.com', '55f87c4e935ab2caeddd6e6ddf9aaaba', '2442dee220afe7c672f3cbe370a5cc58eb3ecc9e3f381c9b4276f5ea6924f8fb'),
(3, 1, 'Одинцов Серафим Артёмович', 'yzls62@outlook.com', '7fa7efa7e4839a44eafb85647304ef9b', 'b4c69f632bf859d3d1772c061d0f1fee8fec2938ba8d7f031e470a1d7b87d2e3'),
(4, 2, 'Михайлюк Анна Вячеславовна', '1diph5e@tutanota.com', '7ea3b2569636db0c2db84ae5deae9551', 'ce02077f314f9b212b7e06d4f5fb8f6d58dda29b132a6c1bdb88e440d9b6d334'),
(5, 2, 'Ситдикова Елена Анатольевна', 'tjde7c@yahoo.com', '5d8654775f16c589fece61af5e2e0660', '18da31dd3d630385b67c6f5368a981d36f5fe01735eb6776aa3f5632e5d92b71'),
(6, 2, 'Никифорова Весения Николаевна', 'wpmrc3do@tutanota.com', '478a6afca983ec17e2040253f421aec4', 'c70c3019c85f14069c57955ee0ef4c6117bf8dce1d00f3673b1febb44c308e11'),
(7, 3, 'Степанов Михаил Артёмович', '5d4zbu@tutanota.com', '2813141da3f0197899e51fa2ecd46962', '64cb0c3217121123d4c60a9a05b1c3d006333af4d7644423eafb9b5e329112ca'),
(8, 3, 'Ворсин Петр Евгеньевич', 'ptec8ym@yahoo.com', '117469a1a114f525933721a1e86a422d', 'e0056ec16eac3082d770975fc87407cc436d7db1ea50f4115ed67f4a72c6c498'),
(9, 3, 'Старикова Елена Павловна', '1qz4kw@mail.com', '20844b49b99177c77de36f1fbb446fd7', '94594821ec3ae568836a8204f95827a0740315af4f71f8e3058f56c44f2ecf40'),
(10, 3, 'Сазонов Руслан Германович', '4np6se@mail.com', '7d5a959dcf08e41315cd926daa16237c', 'e37b72d6baf6ee967594e8337f56b358ca6b748dabcb5de0950ead62d59b8dd8');

INSERT INTO units VALUES
(1, 'шт.');

INSERT INTO suppliers VALUES
(1, 'Pikeshop'),
(2, 'Playbig'),
(3, 'Knauf'),
(4, 'CHILITOY'),
(5, 'Vinylon');

INSERT INTO manufacturers VALUES
(1, 'ABSпластик'),
(2, 'BambiniFelici'),
(3, 'Junion');

INSERT INTO categories VALUES
(1, 'Игровой набор'),
(2, 'Конструктор'),
(3, 'Детский музыкальный инструмент'),
(4, 'Машинка');

INSERT INTO products VALUES
(1, 'PMEZMH', 'Детский игровой набор машинок Щенячий патруль / Dogs mini . 9 героев + 9 инерфионных машинок', 1, 141400, 1, 1, 1, 2200, 50, 'Детский набор машинок с героями мультсериала «Щенячий патруль» подойдет как для мальчиков, так и для девочек. В детский набор входит 9 фигурок щенков спасателей.', 'products/1.jpg'),
(2, 'BPV4MM', 'Конструктор Гарри Поттер Сова Букля 630 деталей совместим с lego harry potter, лего совместимый)', 1, 77100, 2, 1, 2, 1500, 26, 'Коллекционная модель Букля состоит из множества потрясающих элементов, а также специального механизма внутри. С его помощью можно плавно поднимать-опускать крылья птицы.', 'products/2.jpg'),
(3, 'JVL42J', 'Музыкальные инструменты для детей, ксилофон, барабаны, развивающие игрушки, игрушки для детей', 1, 275000, 2, 2, 3, 1500, 0, 'Откройте мир музыки для вашего ребенка с этой уникальной игрушкой! Это многофункциональное музыкальное чудо объединяет в себе всё, что нужно для творческого развития.', 'products/3.jpg'),
(4, 'F895RB', 'Машинка игрушка диско шар светящаяся музыкальная', 1, 36800, 3, 1, 4, 600, 7, 'Светящаяся музыкальная машина с диско шаром переливается разными цветами, играет ритмичные мелодии, объезжает препятствия и крутится, поэтому с ней точно не будет скучно.', 'products/4.jpg'),
(5, '3XBOTN', 'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track, с машинкой и удобным хранением, HTK16', 1, 342600, 3, 2, 1, 1000, 21, 'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track - это уникальная игра, которая позволит вам испытать себя и своих друзей в скорости и ловкости. Этот набор состоит из металлической дорожки с циклоном, которая создает потрясающий эффект и добавляет дополнительную сложность в игру.', 'products/5.jpg'),
(6, '3L7RCZ', 'Игровой набор с деревянными машинками Стройплощадка Кран-Паркс, Junion', 1, 740000, 3, 3, 1, 1500, 0, 'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', 'products/6.jpg'),
(7, 'S72AM3', 'Синтезатор детский с микрофоном 61 клавиша', 1, 174900, 4, 3, 3, 1000, 35, 'Откройте для ребенка дверь в мир музыки с детским синтезатором! Этот компактный инструмент с микрофоном станет верным другом для юных музыкантов, помогая им развивать творческий потенциал и получать удовольствие от игры.', 'products/7.jpg'),
(8, '2G3280', 'Деревянный игровой набор JUNION Стройплощадка "Кран-Паркс" с подъёмным, строительным краном и машинками, 18 предметов, подвижные элементы', 1, 162400, 5, 3, 1, 900, 20, 'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', 'products/8.jpg'),
(9, 'MIO8YV', 'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', 1, 30500, 5, 2, 3, 900, 31, 'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', 'products/9.jpg'),
(10, 'UER2QD', 'Большой набор опытов и экспериментов для детей 14 в 1', 1, 250600, 5, 2, 1, 800, 27, 'Большой набор опытов и экспериментов для детей 14 в 1', 'products/10.jpg');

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
(6, 1, 2),
(6, 2, 2),
(7, 3, 1),
(7, 4, 1),
(8, 5, 10),
(8, 6, 10),
(9, 7, 5),
(9, 8, 4),
(10, 9, 2),
(10, 10, 2);

COMMIT;
