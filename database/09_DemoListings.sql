/* RentHome — полная замена каталога на 15 оформленных демонстрационных объявлений.
   ВНИМАНИЕ: удаляет прежние объявления и связанные с ними бронирования,
   отзывы и сообщения. Пользователей, владельцев и справочники не удаляет.
   Выполнять после 01_CreateDatabase.sql, 03_CreateMessages.sql,
   06_CreatePropertyGallery.sql и 07_CreatePropertyAvailability.sql.
*/
USE RentHomeDb;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.PropertyPhotos', N'U') IS NULL
    THROW 50010, N'Сначала выполните database/06_CreatePropertyGallery.sql.', 1;

/* Демонстрационные владельцы. */
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'demo.owner1@renthome.local')
    INSERT dbo.Users(FullName,Email,PasswordHash,Phone,Role) VALUES(N'Анна Смирнова',N'demo.owner1@renthome.local',N'DEMO_ACCOUNT_NO_LOGIN',N'+375 29 111-22-33',N'Landlord');
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'demo.owner2@renthome.local')
    INSERT dbo.Users(FullName,Email,PasswordHash,Phone,Role) VALUES(N'Максим Ковалёв',N'demo.owner2@renthome.local',N'DEMO_ACCOUNT_NO_LOGIN',N'+375 33 222-33-44',N'Landlord');
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'demo.owner3@renthome.local')
    INSERT dbo.Users(FullName,Email,PasswordHash,Phone,Role) VALUES(N'Елена Мороз',N'demo.owner3@renthome.local',N'DEMO_ACCOUNT_NO_LOGIN',N'+375 25 333-44-55',N'Landlord');

DECLARE @Demo TABLE(CityName NVARCHAR(100),OwnerEmail NVARCHAR(256),Title NVARCHAR(180),Description NVARCHAR(MAX),Address NVARCHAR(300),Price DECIMAL(12,2),Rooms TINYINT,Guests TINYINT,MainPhoto NVARCHAR(500),ExtraPhoto1 NVARCHAR(500),ExtraPhoto2 NVARCHAR(500),Amenities NVARCHAR(500));
INSERT @Demo VALUES
(N'Минск',N'demo.owner1@renthome.local',N'Дизайнерская квартира у парка',N'Светлая квартира с отдельной спальней, просторной гостиной и оборудованной кухней. Большие окна выходят на тихую улицу, рядом парк, кофейни и остановки. Есть всё для комфортного проживания на несколько дней или дольше.',N'Минск, пр-т Независимости, 45',145,2,4,N'Assets/Properties/apartment_minsk_center.jpg',N'Assets/Properties/apartment_minsk_modern.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Wi-Fi,Парковка,Кухня,Стиральная машина,Балкон'),
(N'Минск',N'demo.owner2@renthome.local',N'Апартаменты с панорамными окнами',N'Современные апартаменты с панорамным остеклением и видом на город. Уютная зона отдыха, полноценная кухня, рабочее место и кондиционер. Подойдут для деловой поездки, пары или небольшого семейного отдыха.',N'Минск, ул. Кальварийская, 21',185,2,3,N'Assets/Properties/loft_vitebsk.jpg',N'Assets/Properties/workspace_gomel.jpg',N'Assets/Properties/apartment_minsk_modern.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина,Балкон'),
(N'Минск',N'demo.owner3@renthome.local',N'Студия в современном жилом комплексе',N'Компактная студия с продуманной планировкой: удобная кровать, кухонная зона и место для работы. Свежий интерьер, быстрый Wi-Fi и магазины поблизости. Отличный вариант для одного гостя или пары.',N'Минск, ул. Немига, 12',110,1,2,N'Assets/Properties/kitchen_brest.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Assets/Properties/workspace_gomel.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина'),
(N'Брест',N'demo.owner1@renthome.local',N'Уютная квартира недалеко от Брестской крепости',N'Аккуратная квартира с тёплым интерьером и отдельной спальней. В распоряжении гостей оборудованная кухня, стиральная машина и уютная гостиная. Удобно добираться до исторического центра и главных достопримечательностей.',N'Брест, ул. Гоголя, 12',95,2,3,N'Assets/Properties/kitchen_brest.jpg',N'Assets/Properties/apartment_minsk_center.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Wi-Fi,Кухня,Стиральная машина,Балкон'),
(N'Брест',N'demo.owner2@renthome.local',N'Семейные апартаменты с балконом',N'Просторные апартаменты для семьи или компании друзей. Светлая гостиная, отдельные спальные места, полноценная кухня и балкон. Во дворе предусмотрена парковка, рядом супермаркет и остановка транспорта.',N'Брест, ул. Московская, 84',155,3,5,N'Assets/Properties/apartment_minsk_modern.jpg',N'Assets/Properties/duplex_mogilev.jpg',N'Assets/Properties/kitchen_brest.jpg',N'Wi-Fi,Парковка,Кухня,Стиральная машина,Балкон'),
(N'Гродно',N'demo.owner3@renthome.local',N'Квартира в историческом центре',N'Комфортная квартира в удобной части города. Нейтральный современный интерьер, уютная спальня, гостиная и кухня со всем необходимым. В пешей доступности кафе, прогулочные улицы и городские достопримечательности.',N'Гродно, ул. Ожешко, 18',135,2,4,N'Assets/Properties/bedroom_grodno.jpg',N'Assets/Properties/apartment_minsk_center.jpg',N'Assets/Properties/kitchen_brest.jpg',N'Wi-Fi,Кухня,Стиральная машина,Балкон'),
(N'Гродно',N'demo.owner1@renthome.local',N'Семейный дом с зелёным двориком',N'Отдельный дом с просторной гостиной, несколькими спальнями и собственной территорией. Можно готовить на оборудованной кухне, отдыхать во дворе и пользоваться парковочным местом. Подойдёт для спокойного семейного отдыха.',N'Гродно, ул. Озёрная, 8',230,3,6,N'Assets/Properties/house_minsk_suburb.jpg',N'Assets/Properties/cottage_braslav.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Wi-Fi,Парковка,Кухня,Стиральная машина'),
(N'Витебск',N'demo.owner2@renthome.local',N'Коттедж с камином у леса',N'Деревянный коттедж с атмосферной гостиной, камином и видом на зелёный участок. Есть кухня, обеденная зона и удобные спальни. Хороший выбор для выходных за городом и отдыха небольшой компанией.',N'Витебск, пригород, ул. Лесная, 4',260,3,6,N'Assets/Properties/cottage_braslav.jpg',N'Assets/Properties/house_minsk_suburb.jpg',N'Assets/Properties/duplex_mogilev.jpg',N'Wi-Fi,Парковка,Кухня'),
(N'Витебск',N'demo.owner3@renthome.local',N'Лофт с рабочей зоной',N'Апартаменты в лаконичном стиле с отдельным рабочим местом и удобной зоной отдыха. Подойдут тем, кто совмещает поездку с работой. Есть Wi-Fi, кухня и стиральная машина.',N'Витебск, пр-т Черняховского, 7',120,2,3,N'Assets/Properties/loft_vitebsk.jpg',N'Assets/Properties/workspace_gomel.jpg',N'Assets/Properties/apartment_minsk_modern.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина'),
(N'Гомель',N'demo.owner1@renthome.local',N'Светлая квартира для короткой поездки',N'Уютная квартира с современной мебелью и удобной планировкой. Отдельная спальня, гостиная и оборудованная кухня позволяют чувствовать себя как дома. Рядом находятся магазины и остановки общественного транспорта.',N'Гомель, ул. Советская, 29',105,2,3,N'Assets/Properties/apartment_minsk_modern.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Assets/Properties/kitchen_brest.jpg',N'Wi-Fi,Кухня,Стиральная машина,Балкон'),
(N'Гомель',N'demo.owner2@renthome.local',N'Апартаменты с удобным местом для работы',N'Функциональные апартаменты с письменным столом, быстрым интернетом и спокойной атмосферой. Есть полноценная кухня, стиральная машина и удобная кровать. Подходят для командировки или длительного проживания.',N'Гомель, ул. Кирова, 41',125,1,2,N'Assets/Properties/workspace_gomel.jpg',N'Assets/Properties/loft_vitebsk.jpg',N'Assets/Properties/apartment_minsk_center.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина'),
(N'Могилёв',N'demo.owner3@renthome.local',N'Двухуровневая квартира с просторной гостиной',N'Стильная двухуровневая квартира с современной мебелью. На первом уровне расположены гостиная и кухня, на втором — спальная зона. Подходит для семьи или компании друзей, приехавших на несколько дней.',N'Могилёв, ул. Первомайская, 17',170,2,4,N'Assets/Properties/duplex_mogilev.jpg',N'Assets/Properties/loft_vitebsk.jpg',N'Assets/Properties/workspace_gomel.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина,Балкон'),
(N'Могилёв',N'demo.owner1@renthome.local',N'Тихая квартира рядом с набережной',N'Светлая квартира в спокойном районе недалеко от набережной. Удобная спальня, гостиная с мягкой мебелью и кухня с необходимой техникой. Отлично подойдёт для пары или небольшой семьи.',N'Могилёв, ул. Большая Гражданская, 22',115,2,3,N'Assets/Properties/bedroom_grodno.jpg',N'Assets/Properties/apartment_minsk_center.jpg',N'Assets/Properties/kitchen_brest.jpg',N'Wi-Fi,Парковка,Кухня,Стиральная машина'),
(N'Минск',N'demo.owner2@renthome.local',N'Дом с террасой для большой компании',N'Современный загородный дом с большой гостиной, несколькими спальнями и террасой. Пространства достаточно для семейного отдыха или встречи с друзьями. На территории есть парковка, внутри — оборудованная кухня и Wi-Fi.',N'Минский район, д. Тарасово, 15',320,4,8,N'Assets/Properties/house_minsk_suburb.jpg',N'Assets/Properties/cottage_braslav.jpg',N'Assets/Properties/duplex_mogilev.jpg',N'Wi-Fi,Парковка,Кухня,Стиральная машина'),
(N'Брест',N'demo.owner3@renthome.local',N'Минималистичные апартаменты для двоих',N'Небольшие апартаменты с лаконичным интерьером, удобной кроватью и компактной кухней. Хороший вариант для романтической поездки или короткой остановки в городе. Есть Wi-Fi и стиральная машина.',N'Брест, ул. Пушкинская, 31',100,1,2,N'Assets/Properties/apartment_minsk_center.jpg',N'Assets/Properties/kitchen_brest.jpg',N'Assets/Properties/bedroom_grodno.jpg',N'Wi-Fi,Кондиционер,Кухня,Стиральная машина');

/* Удаляем прежний каталог вместе с зависимыми тестовыми данными. */
IF OBJECT_ID(N'dbo.Messages',N'U') IS NOT NULL DELETE m FROM dbo.Messages m INNER JOIN dbo.Properties p ON p.PropertyId=m.PropertyId;
DELETE r FROM dbo.Reviews r INNER JOIN dbo.Properties p ON p.PropertyId=r.PropertyId;
DELETE b FROM dbo.Bookings b INNER JOIN dbo.Properties p ON p.PropertyId=b.PropertyId;
DELETE FROM dbo.Properties;

/* Добавляем ровно 15 новых объявлений. */
INSERT dbo.Properties(OwnerId,CityId,Title,Description,Address,PricePerNight,Rooms,Guests,MainPhotoPath,ModerationStatus)
SELECT u.UserId,c.CityId,d.Title,d.Description,d.Address,d.Price,d.Rooms,d.Guests,d.MainPhoto,N'Approved'
FROM @Demo d JOIN dbo.Users u ON u.Email=d.OwnerEmail JOIN dbo.Cities c ON c.Name=d.CityName;

INSERT dbo.PropertyAmenities(PropertyId,AmenityId)
SELECT p.PropertyId,a.AmenityId FROM @Demo d
JOIN dbo.Properties p ON p.Title=d.Title AND p.Address=d.Address
CROSS APPLY STRING_SPLIT(d.Amenities,N',') s
JOIN dbo.Amenities a ON a.Name=LTRIM(RTRIM(s.value));

INSERT dbo.PropertyPhotos(PropertyId,PhotoPath,SortOrder)
SELECT p.PropertyId,x.PhotoPath,x.SortOrder FROM @Demo d
JOIN dbo.Properties p ON p.Title=d.Title AND p.Address=d.Address
CROSS APPLY (VALUES(d.MainPhoto,0),(d.ExtraPhoto1,1),(d.ExtraPhoto2,2)) x(PhotoPath,SortOrder);

COMMIT TRANSACTION;
PRINT N'Каталог полностью обновлён: добавлено 15 объявлений с описаниями, удобствами и фотогалереями.';
GO
