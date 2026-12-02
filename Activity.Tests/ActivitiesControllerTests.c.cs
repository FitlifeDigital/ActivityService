using Activity.Api.Controllers;
using Activity.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Activity.Tests;

[TestClass]
public class ActivitiesControllerTests
{
    [TestMethod]
    public void GetMemberStatus_CallsRepository_AndReturnsOk()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        mockRepo.Setup(r => r.GetLastActivity(memberId))
            .Returns(DateTime.UtcNow.AddDays(-2));

        var policy = new InactivityPolicy(TimeSpan.FromDays(14));
        var controller = new ActivitiesController(mockRepo.Object, policy);

        // Act
        var result = controller.GetMemberStatus(memberId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        mockRepo.Verify(r => r.GetLastActivity(memberId), Times.Once);
    }
}