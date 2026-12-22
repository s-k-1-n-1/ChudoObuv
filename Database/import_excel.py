# Формирует ChudoObuv.sql и chudo_obuv.db из Excel-файлов заказчика
import os
import sqlite3
import openpyxl

base_dir = os.path.dirname(os.path.abspath(__file__))
excel_dir = os.path.join(base_dir, '..', 'Excel')
sql_path = os.path.join(base_dir, 'ChudoObuv.sql')
db_path = os.path.join(base_dir, 'chudo_obuv.db')

SCHEMA = """PRAGMA foreign_keys = ON;

CREATE TABLE Roles (
    RoleId INTEGER PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE Users (
    UserId INTEGER PRIMARY KEY,
    Surname TEXT NOT NULL,
    FirstName TEXT NOT NULL,
    Patronymic TEXT NOT NULL,
    Login TEXT NOT NULL UNIQUE,
    RoleId INTEGER NOT NULL REFERENCES Roles(RoleId) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Categories (
    CategoryId INTEGER PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE Subcategories (
    SubcategoryId INTEGER PRIMARY KEY,
    CategoryId INTEGER NOT NULL REFERENCES Categories(CategoryId) ON DELETE RESTRICT ON UPDATE CASCADE,
    Name TEXT NOT NULL,
    UNIQUE (CategoryId, Name)
);

CREATE TABLE Productions (
    ProductionId INTEGER PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE Products (
    ProductId INTEGER PRIMARY KEY,
    SubcategoryId INTEGER NOT NULL REFERENCES Subcategories(SubcategoryId) ON DELETE RESTRICT ON UPDATE CASCADE,
    ProductionId INTEGER NOT NULL REFERENCES Productions(ProductionId) ON DELETE RESTRICT ON UPDATE CASCADE,
    Name TEXT NOT NULL,
    ImageName TEXT,
    Description TEXT NOT NULL,
    Composition TEXT NOT NULL,
    Price REAL NOT NULL CHECK (Price >= 0),
    UNIQUE (Name, ProductionId)
);

CREATE TABLE Sizes (
    SizeId INTEGER PRIMARY KEY,
    SizeValue REAL NOT NULL UNIQUE
);

CREATE TABLE StockItems (
    StockItemId INTEGER PRIMARY KEY,
    ProductId INTEGER NOT NULL REFERENCES Products(ProductId) ON DELETE RESTRICT ON UPDATE CASCADE,
    SizeId INTEGER NOT NULL REFERENCES Sizes(SizeId) ON DELETE RESTRICT ON UPDATE CASCADE,
    Quantity INTEGER NOT NULL CHECK (Quantity >= 0),
    UNIQUE (ProductId, SizeId)
);

CREATE TABLE Orders (
    OrderId INTEGER PRIMARY KEY,
    OrderDate TEXT NOT NULL,
    UserId INTEGER NOT NULL REFERENCES Users(UserId) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE OrderItems (
    OrderItemId INTEGER PRIMARY KEY,
    OrderId INTEGER NOT NULL REFERENCES Orders(OrderId) ON DELETE CASCADE ON UPDATE CASCADE,
    StockItemId INTEGER NOT NULL REFERENCES StockItems(StockItemId) ON DELETE RESTRICT ON UPDATE CASCADE,
    Quantity INTEGER NOT NULL CHECK (Quantity > 0),
    UnitPrice REAL NOT NULL CHECK (UnitPrice >= 0),
    UNIQUE (OrderId, StockItemId)
);
"""


def read_rows(file_name):
    sheet = openpyxl.load_workbook(os.path.join(excel_dir, file_name), data_only=True).active
    return [row for row in sheet.iter_rows(min_row=2, values_only=True) if row[0] is not None]


def clean(value):
    # Убираем неразрывные и лишние пробелы из Excel
    return ' '.join(str(value).split())


def quote(value):
    if isinstance(value, str):
        return "'" + value.replace("'", "''") + "'"
    return str(value)


def add_insert(lines, table, values):
    lines.append(f"INSERT INTO {table} VALUES ({', '.join(quote(v) for v in values)});")


def get_id(dictionary, key, lines, table, values):
    if key not in dictionary:
        dictionary[key] = len(dictionary) + 1
        add_insert(lines, table, [dictionary[key]] + values)
    return dictionary[key]


lines = []
roles = {}
users = {}
categories = {}
subcategories = {}
productions = {}
products = {}
sizes = {}
stock_items = {}
orders = {}

for number, row in enumerate(read_rows('Users_import.xlsx'), 1):
    surname, first_name, patronymic, login, role = [clean(v) for v in row]
    role_id = get_id(roles, role, lines, 'Roles', [role])
    users[f'{surname} {first_name} {patronymic}'] = number
    add_insert(lines, 'Users', [number, surname, first_name, patronymic, login, role_id])

for number, row in enumerate(read_rows('Products_import.xlsx'), 1):
    category, subcategory, image, name, production, description, composition, price = row
    category = clean(category)
    subcategory = clean(subcategory)
    name = clean(name)
    production = clean(production)
    category_id = get_id(categories, category, lines, 'Categories', [category])
    subcategory_id = get_id(subcategories, (category_id, subcategory), lines, 'Subcategories', [category_id, subcategory])
    production_id = get_id(productions, production, lines, 'Productions', [production])
    products[(name, production)] = number
    add_insert(lines, 'Products', [number, subcategory_id, production_id, name, clean(image), clean(description), clean(composition), price])


def find_product(name, production):
    key = (clean(name), clean(production))
    if key in products:
        return products[key]
    # В остатках и заказах часть названия может быть сокращена
    found = [product_id for (full_name, maker), product_id in products.items()
             if maker == key[1] and full_name.startswith(key[0] + ' —')]
    if len(found) != 1:
        raise ValueError(f'Товар не найден: {key}')
    return found[0]


for row in read_rows('Sizes_import.xlsx'):
    size = float(row[0])
    get_id(sizes, size, lines, 'Sizes', [size])

for number, row in enumerate(read_rows('Stock_Items_import.xlsx'), 1):
    name, production, size, quantity = row
    key = (find_product(name, production), sizes[float(size)])
    stock_items[key] = number
    add_insert(lines, 'StockItems', [number, key[0], key[1], quantity])

item_number = 0
for row in read_rows('Orders_import.xlsx'):
    order_id, order_date, customer, category, name, production, size, quantity, price = row
    if order_id not in orders:
        orders[order_id] = order_id
        add_insert(lines, 'Orders', [order_id, order_date.strftime('%Y-%m-%d'), users[clean(customer)]])
    item_number += 1
    key = (find_product(name, production), sizes[float(size)])
    add_insert(lines, 'OrderItems', [item_number, order_id, stock_items[key], quantity, price])

script = SCHEMA + '\nBEGIN TRANSACTION;\n' + '\n'.join(lines) + '\nCOMMIT;\n'
with open(sql_path, 'w', encoding='utf-8') as sql_file:
    sql_file.write(script)

if os.path.exists(db_path):
    os.remove(db_path)
connection = sqlite3.connect(db_path)
connection.executescript(script)
connection.close()
print('Готово')
