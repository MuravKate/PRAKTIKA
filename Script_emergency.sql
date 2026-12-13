-- Script_emergency.sql
CREATE DATABASE IF NOT EXISTS `drawing_shop_db` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE `drawing_shop_db`;

-- 1. Роли
CREATE TABLE IF NOT EXISTS Role (id INT AUTO_INCREMENT PRIMARY KEY, permissions VARCHAR(100) NOT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 2. Пользователи (VARCHAR(64) для хеша)
CREATE TABLE IF NOT EXISTS `User` (id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(150) NOT NULL, login VARCHAR(100) NOT NULL UNIQUE, password VARCHAR(64) NOT NULL, role_id INT NOT NULL, CONSTRAINT fk_user_role FOREIGN KEY (role_id) REFERENCES Role(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 3. Клиенты
CREATE TABLE IF NOT EXISTS Client (id INT AUTO_INCREMENT PRIMARY KEY, full_name VARCHAR(150) NOT NULL, phone VARCHAR(30) NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 4. Статусы
CREATE TABLE IF NOT EXISTS OrderStatus (id INT AUTO_INCREMENT PRIMARY KEY, status_name VARCHAR(50) NOT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 5. Категории
CREATE TABLE IF NOT EXISTS Category (id INT AUTO_INCREMENT PRIMARY KEY, category_name VARCHAR(100) NOT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 6. Поставщики
CREATE TABLE IF NOT EXISTS Supplier (id INT AUTO_INCREMENT PRIMARY KEY, name VARCHAR(150) NOT NULL, contact_person VARCHAR(150) NULL, phone VARCHAR(30) NULL, email VARCHAR(100) NULL, address VARCHAR(255) NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 7. Товары (с supplier_id)
CREATE TABLE IF NOT EXISTS Product (id INT AUTO_INCREMENT PRIMARY KEY, category_id INT NULL, supplier_id INT NULL, name VARCHAR(255) NOT NULL, description TEXT NULL, quantity INT NOT NULL DEFAULT 0, price DECIMAL(10,2) NOT NULL, image VARCHAR(255) NULL, CONSTRAINT fk_product_category FOREIGN KEY (category_id) REFERENCES Category(id) ON DELETE SET NULL, CONSTRAINT fk_product_supplier FOREIGN KEY (supplier_id) REFERENCES Supplier(id) ON DELETE SET NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 8. Заказы
CREATE TABLE IF NOT EXISTS `Order` (id INT AUTO_INCREMENT PRIMARY KEY, order_date DATE NOT NULL, user_id INT NOT NULL, status_id INT NOT NULL, total_cost DECIMAL(10,2) NOT NULL DEFAULT 0, client_id INT NOT NULL, CONSTRAINT fk_order_user FOREIGN KEY (user_id) REFERENCES `User`(id), CONSTRAINT fk_order_status FOREIGN KEY (status_id) REFERENCES OrderStatus(id), CONSTRAINT fk_order_client FOREIGN KEY (client_id) REFERENCES Client(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 9. Состав заказа
CREATE TABLE IF NOT EXISTS OrderItem (id INT AUTO_INCREMENT PRIMARY KEY, product_id INT NOT NULL, quantity INT NOT NULL, total_cost DECIMAL(10,2) NOT NULL, order_id INT NOT NULL, CONSTRAINT fk_item_product FOREIGN KEY (product_id) REFERENCES Product(id), CONSTRAINT fk_item_order FOREIGN KEY (order_id) REFERENCES `Order`(id) ON DELETE CASCADE) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- 10. Списания
CREATE TABLE IF NOT EXISTS WriteOff (id INT AUTO_INCREMENT PRIMARY KEY, user_id INT NOT NULL, product_id INT NOT NULL, quantity INT NOT NULL, reason VARCHAR(255) NOT NULL, total_cost DECIMAL(10,2) NOT NULL, write_off_date DATETIME NOT NULL, CONSTRAINT fk_wo_user FOREIGN KEY (user_id) REFERENCES `User`(id), CONSTRAINT fk_wo_product FOREIGN KEY (product_id) REFERENCES Product(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Базовые данные (с хешированными паролями)
INSERT IGNORE INTO Role (id, permissions) VALUES (1, 'Администратор'), (2, 'Товаровед'), (3, 'Продавец');
INSERT IGNORE INTO OrderStatus (id, status_name) VALUES (1, 'Новый'), (2, 'В обработке'), (3, 'Завершён'), (4, 'Отменён');

INSERT IGNORE INTO Category (id, category_name) VALUES
(1, 'Карандаши и графика'), (2, 'Краски'), (3, 'Кисти'), (4, 'Бумага'), (5, 'Наборы'), (6, 'Мольберты'), (7, 'Скульптура'), (8, 'Черчение');

INSERT IGNORE INTO `User` (id, full_name, login, password, role_id) VALUES
(1, 'Иванов Иван Иванович', 'admin', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 1),
(2, 'Петров Пётр Петрович', 'tovaroved', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 2),
(3, 'Сидоров Сидор Сидорович', 'prodavec', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 3);

INSERT IGNORE INTO Supplier (id, name, contact_person, phone, email, address) VALUES
(1, 'ООО «АртСнаб»', 'Иванов Игорь Петрович', '+7-495-111-22-33', 'info@artsnab.ru', 'Москва, ул. Ленина, 15'),
(2, 'ООО «Кисточка»', 'Петрова Мария Андреевна', '+7-812-222-33-44', 'sales@kistochka.ru', 'Санкт-Петербург, Невский пр., 45');

INSERT IGNORE INTO Client (id, full_name, phone) VALUES
(1, 'Смирнова Анна Сергеевна', '+7-900-111-22-33'),
(2, 'Кузнецов Олег Петрович', '+7-900-444-55-66');

INSERT IGNORE INTO Product (id, category_id, supplier_id, name, description, quantity, price, image) VALUES
(1, 1, 1, 'Карандаш графический HB', 'Классический', 150, 45.00, 'pencil_hb.png'),
(2, 2, 2, 'Набор акварельных красок 12 цв.', 'Медовая', 40, 890.00, 'watercolor12.png'),
(3, 3, 1, 'Кисть синтетика №6', 'Круглая', 80, 120.00, 'brush6.png'),
(4, 4, 2, 'Бумага для акварели А4', 'Папка', 60, 350.00, 'paper_a4.png'),
(5, 5, 1, 'Набор для рисования начинающего', 'Набор', 25, 1500.00, 'set_beginner.png');

INSERT IGNORE INTO `Order` (id, order_date, user_id, status_id, total_cost, client_id) VALUES
(1, '2025-01-05', 3, 1, 935.00, 1),
(2, '2025-01-06', 3, 2, 240.00, 2);

INSERT IGNORE INTO OrderItem (order_id, product_id, quantity, total_cost) VALUES
(1, 1, 1, 45.00), (1, 2, 1, 890.00),
(2, 3, 2, 240.00);