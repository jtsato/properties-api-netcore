using Core.Commons.Models;
using Core.Domains.Properties.Query;
using Infra.MongoDB.Domains.Properties.Model;
using Infra.MongoDB.Domains.Properties.Repository;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Xunit;
using Xunit.Abstractions;

namespace IntegrationTest.Infra.MongoDB.Domains.Properties.Repository;

public sealed class SearchPropertiesFilterBuilderTest(ITestOutputHelper testOutputHelper)
{

    [Trait("Category", "Database collection [NoContext]")]
    [Fact(DisplayName = "Success to build a single status filter definition when other values are not relevant")]
    public void SuccessToBuildASingleStatusFilterDefinitionWhenOtherValuesAreNotRelevant()
    {
        // Arrange
        SearchPropertiesQuery searchPropertiesQuery =
            new SearchPropertiesQuery(
                types: ["ALL"],
                advertise: new SearchPropertiesQueryAdvertise(transaction: "ALL"),
                attributes: new SearchPropertiesQueryAttributes(
                    numberOfBedrooms: Range<byte>.Of(from: 0, to: 0),
                    numberOfToilets: Range<byte>.Of(from: 0, to: 0),
                    numberOfGarages: Range<byte>.Of(from: 0, to: 0),
                    area: Range<int>.Of(from: 0, to: 0),
                    builtArea: Range<int>.Of(from: 0, to: 0)),
                location:
                new SearchPropertiesQueryLocation(
                    state: "",
                    city: "",
                    districts: []),
                prices:
                new SearchPropertiesQueryPrices
                (
                    sellingPrice: Range<float>.Of(from: 0, to: 0),
                    rentalTotalPrice: Range<float>.Of(from: 0, to: 0)
                ),
                status: "ALL",
                ranking: 0
            );

        // Act
        FilterDefinition<PropertyEntity> filterDefinition = SearchPropertiesFilterBuilder.Build(searchPropertiesQuery);

        // Assert
        Assert.NotNull(filterDefinition);

        BsonDocument document = GetBsonDocument(filterDefinition);

        testOutputHelper.WriteLine(document.ToString());

        Assert.Equal(7, document.ElementCount);

        Assert.Equal("ACTIVE", document["status"].AsString);
        Assert.Equal(255, document["numberOfBedrooms"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(999999, document["area"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
    }

    [Trait("Category", "Database collection [NoContext]")]
    [Fact(DisplayName = "Success to build filter definition when values are relevant")]
    public void SuccessToBuildFilterDefinitionWhenValuesAreRelevant()
    {
        // Arrange
        SearchPropertiesQuery searchPropertiesQuery =
            new SearchPropertiesQuery(
                types: ["HOUSE"],
                advertise: new SearchPropertiesQueryAdvertise(transaction: "RENT"),
                attributes: new SearchPropertiesQueryAttributes(
                    numberOfBedrooms: Range<byte>.Of(from: 1, to: 2),
                    numberOfToilets: Range<byte>.Of(from: 1, to: 2),
                    numberOfGarages: Range<byte>.Of(from: 1, to: 2),
                    area: Range<int>.Of(from: 1, to: 2),
                    builtArea: Range<int>.Of(from: 1, to: 2)),
                location:
                new SearchPropertiesQueryLocation(
                    state: "São Paulo",
                    city: "São Paulo",
                    districts: ["Vila Mariana"]),
                prices:
                new SearchPropertiesQueryPrices
                (
                    sellingPrice: Range<float>.Of(from: 1, to: 2),
                    rentalTotalPrice: Range<float>.Of(from: 1, to: 2)
                ),
                status: "ACTIVE",
                ranking: 0
            );

        // Act
        FilterDefinition<PropertyEntity> filterDefinition = SearchPropertiesFilterBuilder.Build(searchPropertiesQuery);

        // Assert
        Assert.NotNull(filterDefinition);

        BsonDocument document = GetBsonDocument(filterDefinition);

        testOutputHelper.WriteLine(document.ToString());

        Assert.Equal(12, document.ElementCount);

        Assert.Equal("HOUSE", document["type"].AsBsonDocument.GetElement("$in").Value.AsBsonArray[0].AsString);
        Assert.Equal("RENT", document["transaction"].AsString);
        Assert.Equal("ACTIVE", document["status"].AsString);
        Assert.Equal("São Paulo", document["city"].AsString);
        Assert.Equal("São Paulo", document["state"].AsString);
        Assert.Equal("Vila Mariana", document["district"].AsBsonDocument.GetElement("$in").Value.AsBsonArray[0].AsString);
        Assert.Equal(1, document["numberOfBedrooms"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.Equal(2, document["numberOfBedrooms"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(1, document["numberOfToilets"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.Equal(2, document["numberOfToilets"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(1, document["numberOfGarages"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.Equal(2, document["numberOfGarages"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(1, document["area"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.Equal(2, document["area"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(1, document["builtArea"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.Equal(2, document["builtArea"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
    }

    [Trait("Category", "Database collection [NoContext]")]
    [Fact(DisplayName = "Success to build filter definition for sale with the upper bounds limited to the default values")]
    public void SuccessToBuildFilterDefinitionForSaleWithTheUpperBoundsLimitedToTheDefaultValues()
    {
        // Arrange
        SearchPropertiesQuery searchPropertiesQuery = new SearchPropertiesQueryBuilder()
            .WithTransaction("SALE")
            .WithToArea(1000000)
            .WithRanking(3)
            .WithMinSellingPrice(100)
            .WithToSellingPrice(200)
            .Build();

        // Act
        BsonDocument document = GetBsonDocument(SearchPropertiesFilterBuilder.Build(searchPropertiesQuery));

        testOutputHelper.WriteLine(document.ToString());

        // Assert
        Assert.Equal("SALE", document["transaction"].AsString);
        Assert.Equal(new BsonDocument {{"$gte", 100.0}, {"$lte", 200.0}}, document["sellingPrice"].AsBsonDocument);
        Assert.Equal(999999, document["area"].AsBsonDocument.GetElement("$lte").Value.ToInt32());
        Assert.Equal(3, document["ranking"].AsBsonDocument.GetElement("$gte").Value.ToInt32());
        Assert.False(document.Contains("rentalTotalPrice"));
    }

    [Trait("Category", "Database collection [NoContext]")]
    [Fact(DisplayName = "Success to build filter definition with each price range bound to its own transaction")]
    public void SuccessToBuildFilterDefinitionWithEachPriceRangeBoundToItsOwnTransaction()
    {
        // Arrange
        SearchPropertiesQuery searchPropertiesQuery = new SearchPropertiesQueryBuilder()
            .WithTransaction("ALL")
            .WithMinSellingPrice(100)
            .WithToSellingPrice(200)
            .WithFromRentalTotalPrice(10)
            .WithToRentalTotalPrice(20)
            .Build();

        // Act
        BsonDocument document = GetBsonDocument(SearchPropertiesFilterBuilder.Build(searchPropertiesQuery));

        testOutputHelper.WriteLine(document.ToString());

        // Assert
        BsonArray expected =
        [
            new BsonDocument
            {
                {"rentalTotalPrice", new BsonDocument {{"$gte", 10.0}, {"$lte", 20.0}}},
                {"transaction", new BsonDocument("$ne", "SALE")}
            },
            new BsonDocument
            {
                {"sellingPrice", new BsonDocument {{"$gte", 100.0}, {"$lte", 200.0}}},
                {"transaction", new BsonDocument("$ne", "RENT")}
            }
        ];

        Assert.Equal(expected, document["$or"].AsBsonArray);
        Assert.False(document.Contains("transaction"));
    }

    private static BsonDocument GetBsonDocument<T>(FilterDefinition<T> filterDefinition)
    {
        IBsonSerializerRegistry serializerRegistry = BsonSerializer.SerializerRegistry;
        IBsonSerializer<T> documentSerializer = serializerRegistry.GetSerializer<T>();
        return filterDefinition.Render(new RenderArgs<T>(documentSerializer, serializerRegistry));
    }
}