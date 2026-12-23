using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Core.Commons.Paging;
using Core.Domains.Properties.Gateways;
using Core.Domains.Properties.Models;
using Core.Domains.Properties.Query;
using IntegrationTest.Infra.MongoDB.Commons;
using Xunit;
using Xunit.Abstractions;

namespace IntegrationTest.Infra.MongoDB.Domains.Properties.Providers;

[Collection("Database collection")]
public class SearchPropertiesProviderTest(ITestOutputHelper outputHelper, Context context)
{
    private readonly IRegisterPropertyGateway _registerPropertyGateway = context.ServiceResolver.Resolve<IRegisterPropertyGateway>();
    private readonly ISearchPropertiesGateway _searchPropertiesGateway = context.ServiceResolver.Resolve<ISearchPropertiesGateway>();

    [Trait("Category", "Infrastructure (DB) Integration tests")]
    [Fact(DisplayName = "Successful to search properties")]
    public async Task SuccessfulToSearchProperties()
    {
        // Arrange
        List<Task> tasks = [];

        for (int index = 1; index <= 10; index++)
        {
            Property property =
                new Property
                {
                    Uuid = Guid.NewGuid().ToString(),
                    Type = PropertyType.Apartment,
                    Advertise = new PropertyAdvertise
                    {
                        TenantId = 1,
                        Transaction = Transaction.Rent,
                        Title = "Apartment for rent",
                        Description = "Apartment for rent",
                        Url = "https://www.apartment-for-rent.com",
                        RefId = $"REF 10{index:D2}",
                        Images =
                        [
                            "https://www.apartment-for-rent.com/image1.jpg",
                            "https://www.apartment-for-rent.com/image2.jpg"
                        ],
                        HdImages =
                        [
                            "https://www.apartment-for-rent.com/image1-hd.jpg",
                            "https://www.apartment-for-rent.com/image2-hd.jpg"
                        ]
                    },
                    Attributes = new PropertyAttributes
                    {
                        NumberOfBedrooms = (byte) (2 * index),
                        NumberOfToilets = (byte) (1 * index),
                        NumberOfGarages = (byte) (1 * index),
                        Area = 100 * index,
                        BuiltArea = 200 * index,
                    },
                    Location = new PropertyLocation
                    {
                        State = "Duckland",
                        City = "White Duck",
                        District = "Downtown",
                        Address = $"Good Life Street, 10{index}",
                    },
                    Prices = new PropertyPrices
                    {
                        SellingPrice = 1000 * index,
                        RentalTotalPrice = 1000 * index,
                        RentalPrice = 700 * index,
                        PriceByM2 = 100 * index,
                        Discount = 100 * index,
                        CondominiumFee = 90 * index,
                    },
                    HashKey = "hash-key-1",
                    Ranking = 1,
                    Status = PropertyStatus.Active,
                    CreatedAt = DateTime.Parse("2023-01-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture),
                    UpdatedAt = DateTime.Parse("2023-02-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture),
                };

            tasks.Add(_registerPropertyGateway.ExecuteAsync(property));
        }

        await Task.WhenAll(tasks);

        SearchPropertiesQueryBuilder queryBuilder = new SearchPropertiesQueryBuilder();

        queryBuilder
            .WithTypes(["Apartment"])
            .WithTransaction("Rent")
            .WithState("Duckland")
            .WithCity("White Duck")
            .WithDistricts(["Downtown", "Alta Vista"])
            .WithMinBedrooms(2)
            .WithMaxBedrooms(20)
            .WithMinToilets(1)
            .WithMaxToilets(10)
            .WithMinGarages(1)
            .WithMaxGarages(10)
            .WithFromArea(100)
            .WithToArea(1000)
            .WithMinBuiltArea(200)
            .WithMaxBuiltArea(2000)
            .WithMinSellingPrice(1000)
            .WithToSellingPrice(10000)
            .WithFromRentalTotalPrice(1000)
            .WithToRentalTotalPrice(10000)
            .WithStatus("Active");

        SearchPropertiesQuery query = queryBuilder.Build();

        List<Order> orders =
        [
            new Order(Direction.Desc, "ranking"),
            new Order(Direction.Asc, "createdAt"),
            new Order(Direction.Asc, "updatedAt"),
            new Order(Direction.Asc, "status"),
            new Order(Direction.Asc, "type"),
            new Order(Direction.Desc, "sellingPrice")
        ];

        // Act
        Page<Property> page = await _searchPropertiesGateway.ExecuteAsync(query, PageRequest.Of(2, 3, Sort.By(orders)));

        // Assert
        Assert.NotNull(page);
        outputHelper.WriteLine(page.ToString());

        // Assert
        Assert.NotNull(page);
        Assert.Equal(2, page.Pageable.Page);
        Assert.Equal(3, page.Pageable.Size);
        Assert.Equal(3, page.Pageable.NumberOfElements);
        Assert.Equal(10, page.Pageable.TotalOfElements);
        Assert.Equal(4, page.Pageable.TotalPages);

        Assert.Equal(3, page.Content.Count);
        Property actual = page.Content[0];

        Assert.NotNull(actual);
        Assert.Equal(PropertyType.Apartment, actual.Type);
        Assert.Equal(Transaction.Rent, actual.Advertise.Transaction);
        Assert.Equal("Apartment for rent", actual.Advertise.Title);
        Assert.Equal("Apartment for rent", actual.Advertise.Description);
        Assert.Equal("https://www.apartment-for-rent.com", actual.Advertise.Url);
        Assert.Equal("REF 1004", actual.Advertise.RefId);
        Assert.Equal(2, actual.Advertise.Images.Count);
        Assert.Equal("https://www.apartment-for-rent.com/image1.jpg", actual.Advertise.Images[0]);
        Assert.Equal("https://www.apartment-for-rent.com/image2.jpg", actual.Advertise.Images[1]);
        Assert.Equal(2, actual.Advertise.HdImages.Count);
        Assert.Equal("https://www.apartment-for-rent.com/image1-hd.jpg", actual.Advertise.HdImages[0]);
        Assert.Equal("https://www.apartment-for-rent.com/image2-hd.jpg", actual.Advertise.HdImages[1]);
        Assert.Equal(8, actual.Attributes.NumberOfBedrooms);
        Assert.Equal(4, actual.Attributes.NumberOfToilets);
        Assert.Equal(4, actual.Attributes.NumberOfGarages);
        Assert.Equal(400, actual.Attributes.Area);
        Assert.Equal(800, actual.Attributes.BuiltArea);
        Assert.Equal("Duckland", actual.Location.State);
        Assert.Equal("White Duck", actual.Location.City);
        Assert.Equal("Downtown", actual.Location.District);
        Assert.Equal("Good Life Street, 104", actual.Location.Address);
        Assert.Equal(4000, actual.Prices.SellingPrice);
        Assert.Equal(4000, actual.Prices.RentalTotalPrice);
        Assert.Equal(2800, actual.Prices.RentalPrice);
        Assert.Equal(400, actual.Prices.PriceByM2);
        Assert.Equal(400, actual.Prices.Discount);
        Assert.Equal(360, actual.Prices.CondominiumFee);
        Assert.Equal("hash-key-1", actual.HashKey);
        Assert.Equal(1, actual.Ranking);
        Assert.Equal(PropertyStatus.Active, actual.Status);
        Assert.Equal(DateTime.Parse("2023-01-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture), actual.CreatedAt);
        Assert.Equal(DateTime.Parse("2023-02-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture), actual.UpdatedAt);
    }

    [Trait("Category", "Infrastructure (DB) Integration tests")]
    [Fact(DisplayName = "Successful to search properties with no sort")]
    public async Task SuccessfulToSearchPropertiesWithNoSort()
    {
        // Arrange
        Property property =
            new Property
            {
                Uuid = Guid.NewGuid().ToString(),
                Type = PropertyType.House,
                Advertise = new PropertyAdvertise
                {
                    TenantId = 1,
                    Transaction = Transaction.Rent,
                    Title = "House for rent",
                    Description = "House for rent",
                    Url = "https://www.house-for-rent.com",
                    RefId = "REF 201",
                    Images =
                    [
                        "https://www.house-for-rent.com/image1.jpg",
                        "https://www.house-for-rent.com/image2.jpg"
                    ],
                    HdImages =
                    [
                        "https://www.house-for-rent.com/image1-hd.jpg",
                        "https://www.house-for-rent.com/image2-hd.jpg"
                    ]
                },
                Attributes = new PropertyAttributes
                {
                    NumberOfBedrooms = 2,
                    NumberOfToilets = 1,
                    NumberOfGarages = 1,
                    Area = 100,
                    BuiltArea = 200,
                },
                Location = new PropertyLocation
                {
                    State = "Duckland",
                    City = "White Duck",
                    District = "Alta Vista",
                    Address = "Good Life Street, 201",
                },
                Prices = new PropertyPrices
                {
                    SellingPrice = 1000,
                    RentalTotalPrice = 1000,
                    RentalPrice = 700,
                    PriceByM2 = 100,
                    Discount = 100,
                    CondominiumFee = 90,
                },
                HashKey = "hash-key-1",
                Ranking = 1,
                Status = PropertyStatus.Inactive,
                CreatedAt = DateTime.Parse("2023-01-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture),
                UpdatedAt = DateTime.Parse("2023-02-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture),
            };

        await _registerPropertyGateway.ExecuteAsync(property);

        SearchPropertiesQueryBuilder queryBuilder = new SearchPropertiesQueryBuilder();

        queryBuilder
            .WithTypes(["House"])
            .WithTransaction("Rent")
            .WithState("Duckland")
            .WithCity("White Duck")
            .WithDistricts(["Downtown", "Alta Vista"])
            .WithStatus("Inactive");

        SearchPropertiesQuery query = queryBuilder.Build();

        // Act
        Page<Property> page = await _searchPropertiesGateway.ExecuteAsync(query, PageRequest.Of(0, 3));

        // Assert
        Assert.NotNull(page);
        outputHelper.WriteLine(page.ToString());

        // Assert
        Assert.NotNull(page);
        Assert.Equal(0, page.Pageable.Page);
        Assert.Equal(3, page.Pageable.Size);
        Assert.Equal(1, page.Pageable.NumberOfElements);
        Assert.Equal(1, page.Pageable.TotalOfElements);
        Assert.Equal(1, page.Pageable.TotalPages);

        Assert.Single(page.Content);
        Property actual = page.Content[0];

        Assert.NotNull(actual);
        Assert.Equal(PropertyType.House, actual.Type);
        Assert.Equal(Transaction.Rent, actual.Advertise.Transaction);
        Assert.Equal("House for rent", actual.Advertise.Title);
        Assert.Equal("House for rent", actual.Advertise.Description);
        Assert.Equal("https://www.house-for-rent.com", actual.Advertise.Url);
        Assert.Equal("REF 201", actual.Advertise.RefId);
        Assert.Equal(2, actual.Advertise.Images.Count);
        Assert.Equal("https://www.house-for-rent.com/image1.jpg", actual.Advertise.Images[0]);
        Assert.Equal("https://www.house-for-rent.com/image2.jpg", actual.Advertise.Images[1]);
        Assert.Equal(2, actual.Advertise.HdImages.Count);
        Assert.Equal("https://www.house-for-rent.com/image1-hd.jpg", actual.Advertise.HdImages[0]);
        Assert.Equal("https://www.house-for-rent.com/image2-hd.jpg", actual.Advertise.HdImages[1]);
        Assert.Equal(2, actual.Attributes.NumberOfBedrooms);
        Assert.Equal(1, actual.Attributes.NumberOfToilets);
        Assert.Equal(1, actual.Attributes.NumberOfGarages);
        Assert.Equal(100, actual.Attributes.Area);
        Assert.Equal(200, actual.Attributes.BuiltArea);
        Assert.Equal("Duckland", actual.Location.State);
        Assert.Equal("White Duck", actual.Location.City);
        Assert.Equal("Alta Vista", actual.Location.District);
        Assert.Equal("Good Life Street, 201", actual.Location.Address);
        Assert.Equal(1000, actual.Prices.SellingPrice);
        Assert.Equal(1000, actual.Prices.RentalTotalPrice);
        Assert.Equal(700, actual.Prices.RentalPrice);
        Assert.Equal(100, actual.Prices.PriceByM2);
        Assert.Equal(100, actual.Prices.Discount);
        Assert.Equal(90, actual.Prices.CondominiumFee);
        Assert.Equal("hash-key-1", actual.HashKey);
        Assert.Equal(1, actual.Ranking);
        Assert.Equal(PropertyStatus.Inactive, actual.Status);
        Assert.Equal(DateTime.Parse("2023-01-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture), actual.CreatedAt);
        Assert.Equal(DateTime.Parse("2023-02-01 23:59:59.999", CultureInfo.DefaultThreadCurrentCulture), actual.UpdatedAt);
    }

    [Trait("Category", "Infrastructure (DB) Integration tests")]
    [Fact(DisplayName = "Fail to search properties when there is no properties")]
    public async Task FailToSearchPropertiesWhenThereIsNoProperties()
    {
        // Arrange
        SearchPropertiesQueryBuilder queryBuilder = new SearchPropertiesQueryBuilder();
        queryBuilder.WithState("Rio de Janeiro");

        // Act
        Page<Property> page = await _searchPropertiesGateway.ExecuteAsync(queryBuilder.Build(), PageRequest.Of(0, 1));

        // Assert
        Assert.NotNull(page);
        Assert.Empty(page.Content);

        Pageable pageable = page.Pageable;
        outputHelper.WriteLine(pageable.ToString());

        Assert.NotNull(pageable);
        Assert.Equal(0, pageable.Page);
        Assert.Equal(1, pageable.Size);
        Assert.Equal(0, pageable.NumberOfElements);
        Assert.Equal(0, pageable.TotalOfElements);
        Assert.Equal(0, pageable.TotalPages);
    }

    [Trait("Category", "Infrastructure (DB) Integration tests")]
    [Theory(DisplayName = "Successful to search properties of all transactions by price range")]
    [InlineData(0)]
    [InlineData(1000)]
    public async Task SuccessfulToSearchPropertiesOfAllTransactionsByPriceRange(float minPrice)
    {
        // Arrange
        string state = $"Priceland {minPrice}";

        await _registerPropertyGateway.ExecuteAsync(BuildProperty("RENT-IN", state, Transaction.Rent, sellingPrice: 0, rentalTotalPrice: 1500));
        await _registerPropertyGateway.ExecuteAsync(BuildProperty("RENT-OUT", state, Transaction.Rent, sellingPrice: 0, rentalTotalPrice: 2500));
        await _registerPropertyGateway.ExecuteAsync(BuildProperty("SALE-IN", state, Transaction.Sale, sellingPrice: 1800, rentalTotalPrice: 0));
        await _registerPropertyGateway.ExecuteAsync(BuildProperty("SALE-OUT", state, Transaction.Sale, sellingPrice: 500000, rentalTotalPrice: 0));

        SearchPropertiesQuery query = new SearchPropertiesQueryBuilder()
            .WithTransaction("All")
            .WithState(state)
            .WithMinSellingPrice(minPrice)
            .WithToSellingPrice(2000)
            .WithFromRentalTotalPrice(minPrice)
            .WithToRentalTotalPrice(2000)
            .Build();

        // Act
        Page<Property> page = await _searchPropertiesGateway.ExecuteAsync(query, PageRequest.Of(0, 10, Sort.By([new Order(Direction.Asc, "id")])));

        // Assert
        Assert.Equal(["RENT-IN", "SALE-IN"], page.Content.Select(property => property.Advertise.Title));
    }

    private static Property BuildProperty(string title, string state, Transaction transaction, float sellingPrice, float rentalTotalPrice)
    {
        return new Property
        {
            Uuid = Guid.NewGuid().ToString(),
            Type = PropertyType.House,
            Advertise = new PropertyAdvertise
            {
                TenantId = 1,
                Transaction = transaction,
                Title = title,
                Description = title,
                Url = "https://www.priceland.com",
                RefId = $"{state} {title}",
                Images = [],
                HdImages = []
            },
            Attributes = new PropertyAttributes {NumberOfBedrooms = 1, NumberOfToilets = 1, NumberOfGarages = 1, Area = 100, BuiltArea = 100},
            Location = new PropertyLocation {State = state, City = "White Duck", District = "Downtown", Address = "Good Life Street, 1"},
            Prices = new PropertyPrices {SellingPrice = sellingPrice, RentalTotalPrice = rentalTotalPrice},
            HashKey = $"{state} {title}",
            Ranking = 1,
            Status = PropertyStatus.Active,
            CreatedAt = DateTime.UnixEpoch,
            UpdatedAt = DateTime.UnixEpoch
        };
    }
}