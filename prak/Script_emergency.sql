-- =========================================================
-- ЭКСТРЕННЫЙ СКРИПТ ВОССТАНОВЛЕНИЯ
-- =========================================================

USE `drawing_shop_db`;

-- Таблицы
CREATE TABLE IF NOT EXISTS Role (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    permissions VARCHAR(100) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `User` (
    id         INT AUTO_INCREMENT PRIMARY KEY,
    full_name  VARCHAR(150) NOT NULL,
    login      VARCHAR(100) NOT NULL UNIQUE,
    password   VARCHAR(255) NOT NULL,
    role_id    INT NOT NULL,
    CONSTRAINT fk_user_role FOREIGN KEY (role_id) REFERENCES Role(id) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Client (
    id        INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(150) NOT NULL,
    phone     VARCHAR(30)  NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS OrderStatus (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    status_name VARCHAR(50) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Category (
    id            INT AUTO_INCREMENT PRIMARY KEY,
    category_name VARCHAR(100) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Supplier (
    id             INT AUTO_INCREMENT PRIMARY KEY,
    name           VARCHAR(150) NOT NULL,
    contact_person VARCHAR(150) NULL,
    phone          VARCHAR(30)  NULL,
    email          VARCHAR(100) NULL,
    address        VARCHAR(255) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS Product (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    category_id INT NULL,
    name        VARCHAR(255)  NOT NULL,
    description TEXT          NULL,
    quantity    INT           NOT NULL DEFAULT 0,
    price       DECIMAL(10,2) NOT NULL,
    image       VARCHAR(255)  NULL,
    CONSTRAINT fk_product_category FOREIGN KEY (category_id) REFERENCES Category(id) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Order` (
    id          INT AUTO_INCREMENT PRIMARY KEY,
    order_date  DATE           NOT NULL,
    user_id     INT            NOT NULL,
    status_id   INT            NOT NULL,
    total_cost  DECIMAL(10,2)  NOT NULL DEFAULT 0,
    client_id   INT            NOT NULL,
    CONSTRAINT fk_order_user   FOREIGN KEY (user_id)   REFERENCES `User`(id)        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_order_status FOREIGN KEY (status_id) REFERENCES OrderStatus(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_order_client FOREIGN KEY (client_id) REFERENCES Client(id)      ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS OrderItem (
    id         INT AUTO_INCREMENT PRIMARY KEY,
    product_id INT           NOT NULL,
    quantity   INT           NOT NULL,
    total_cost DECIMAL(10,2) NOT NULL,
    order_id   INT           NOT NULL,
    CONSTRAINT fk_item_product FOREIGN KEY (product_id) REFERENCES Product(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_item_order   FOREIGN KEY (order_id)   REFERENCES `Order`(id) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Базовые данные
INSERT IGNORE INTO Role (id, permissions) VALUES (1, 'Администратор'), (2, 'Товаровед'), (3, 'Продавец');
INSERT IGNORE INTO OrderStatus (id, status_name) VALUES (1, 'Новый'), (2, 'В обработке'), (3, 'Завершён'), (4, 'Отменён');
INSERT IGNORE INTO Category (id, category_name) VALUES (1, 'Карандаши и графика'), (2, 'Краски'), (3, 'Кисти'), (4, 'Бумага'), (5, 'Наборы'), (6, 'Мольберты'), (7, 'Скульптура'), (8, 'Черчение');

INSERT IGNORE INTO `User` (id, full_name, login, password, role_id) VALUES
(1, 'Иванов Иван Иванович', 'admin', '1234', 1),
(2, 'Петров Пётр Петрович', 'tovaroved', '1234', 2),
(3, 'Сидоров Сидор Сидорович', 'prodavec', '1234', 3),
(4, 'Смирнова Анна Сергеевна', 'admin2', '1234', 1),
(5, 'Кузнецов Олег Петрович', 'prodavec2', '1234', 3);

INSERT IGNORE INTO Client (id, full_name, phone) VALUES
(1, 'Смирнова Анна Сергеевна', '+7-900-111-22-33'),
(2, 'Кузнецов Олег Петрович', '+7-900-444-55-66'),
(3, 'Иванова Мария Алексеевна', '+7-901-123-45-67'),
(4, 'Соколов Дмитрий Николаевич', '+7-902-234-56-78'),
(5, 'Петрова Екатерина Андреевна', '+7-903-345-67-89'),
(6, 'Морозов Артём Игоревич', '+7-904-456-78-90'),
(7, 'Волкова Наталья Викторовна', '+7-905-567-89-01'),
(8, 'Зайцев Игорь Олегович', '+7-906-678-90-12'),
(9, 'Павлова Ольга Сергеевна', '+7-907-789-01-23'),
(10, 'Семёнов Владимир Павлович', '+7-908-890-12-34');

INSERT IGNORE INTO Product (id, category_id, name, description, quantity, price, image) VALUES
(1, 1, 'Карандаш графический HB', 'Классический', 150, 45.00, 'pencil_hb.png'),
(2, 2, 'Набор акварельных красок 12 цв.', 'Медовая', 40, 890.00, 'watercolor12.png'),
(3, 3, 'Кисть синтетика №6', 'Круглая', 80, 120.00, 'brush6.png'),
(4, 4, 'Бумага для акварели А4', 'Папка', 60, 350.00, 'paper_a4.png'),
(5, 5, 'Набор для рисования начинающего', 'Набор', 25, 1500.00, 'set_beginner.png'),
(6, 1, 'Карандаш графический 2B', 'Мягкий', 120, 55.00, 'pencil_2b.png'),
(7, 1, 'Карандаш графический 4B', 'Очень мягкий', 110, 65.00, 'pencil_4b.png'),
(8, 1, 'Набор карандашей 12 шт', 'Набор', 45, 380.00, 'pencil_set12.png'),
(9, 1, 'Уголь для рисования', 'Уголь', 70, 210.00, 'charcoal.png'),
(10, 1, 'Сангина художественная', 'Сангина', 55, 180.00, 'sanguine.png');

INSERT IGNORE INTO `Order` (id, order_date, user_id, status_id, total_cost, client_id) VALUES
(1, '2025-01-05', 3, 1, 935.00, 1),
(2, '2025-01-06', 3, 2, 240.00, 2),
(3, '2025-01-07', 3, 3, 1850.00, 3),
(4, '2025-01-08', 5, 4, 55.00, 4),
(5, '2025-01-09', 3, 1, 130.00, 5);

INSERT IGNORE INTO OrderItem (order_id, product_id, quantity, total_cost) VALUES
(1, 1, 1, 45.00), (1, 2, 1, 890.00),
(2, 3, 2, 240.00),
(3, 4, 1, 350.00), (3, 5, 1, 1500.00),
(4, 6, 1, 55.00),
(5, 7, 2, 130.00);