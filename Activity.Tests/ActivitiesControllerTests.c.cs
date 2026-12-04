using Activity.Api.Controllers;
using Activity.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Activity.Tests;

[TestClass]
public class ActivitiesControllerTests
{
    // UÆNDRET: Din eksisterende test for GET /members/{id}/status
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

    // NYT: Tester succes på POST /activities med Moq (201 Created og gemmer 1 gang)
    [TestMethod]
    public void RegisterActivity_ValidRequest_ReturnsCreated()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        var policy = new InactivityPolicy(TimeSpan.FromDays(14));
        var controller = new ActivitiesController(mockRepo.Object, policy);

        // Act
        var result = controller.RegisterActivity(new RegisterActivityRequest(memberId, "Fitness"));

        // Assert
        var created = result as CreatedResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(201, created.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(memberId, It.IsAny<DateTime>()), Times.Once);
    }

    // NYT: Tester fejlscenarie på POST /activities med Moq (400 Bad Request og gemmer aldrig)
    [TestMethod]
    public void RegisterActivity_EmptyMemberId_ReturnsBadRequest()
    {
        // Arrange
        var mockRepo = new Mock<IActivityRepository>();
        var policy = new InactivityPolicy(TimeSpan.FromDays(14));
        var controller = new ActivitiesController(mockRepo.Object, policy);

        // Act
        var result = controller.RegisterActivity(new RegisterActivityRequest(Guid.Empty, "Fitness"));

        // Assert
        var badRequest = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequest);
        Assert.AreEqual(400, badRequest.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(It.IsAny<Guid>(), It.IsAny<DateTime>()), Times.Never);
    }
}