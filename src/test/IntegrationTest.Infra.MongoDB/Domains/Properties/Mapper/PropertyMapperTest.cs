using System;
using Infra.MongoDB.Domains.Properties.Mapper;
using Infra.MongoDB.Domains.Properties.Model;
using Xunit;

namespace IntegrationTest.Infra.MongoDB.Domains.Properties.Mapper;

public sealed class PropertyMapperTest
{
    [Trait("Category", "Database collection [NoContext]")]
    [Theory(DisplayName = "Fail to map property when an enumeration value is unknown")]
    [InlineData("CASTLE", "SALE", "ACTIVE", "Property '7' has an unknown type 'CASTLE'")]
    [InlineData("HOUSE", "BARTER", "ACTIVE", "Property '7' has an unknown transaction 'BARTER'")]
    [InlineData("HOUSE", "SALE", "HAUNTED", "Property '7' has an unknown status 'HAUNTED'")]
    public void FailToMapPropertyWhenAnEnumerationValueIsUnknown(string type, string transaction, string status, string expected)
    {
        // Arrange
        PropertyEntity propertyEntity = new PropertyEntity
        {
            Id = 7,
            Type = type,
            Transaction = transaction,
            Status = status,
            Images = [],
            HdImages = []
        };

        // Act
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => propertyEntity.Map());

        // Assert
        Assert.Equal(expected, exception.Message);
    }
}
