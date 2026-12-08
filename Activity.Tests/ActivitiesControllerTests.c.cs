using Activity.Api.Controllers;
using Activity.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Activity.Tests;

[TestClass]
public class ActivitiesControllerTests
{
    // Tester at GET status henter fra repository og svarer 200 OK
    [TestMethod]
    public async Task GetMemberStatus_CallsRepository_AndReturnsOk()
    {
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        mockRepo.Setup(r => r.GetLastActivity(memberId))
            .Returns(DateTime.UtcNow.AddDays(-2));

        var controller = new ActivitiesController(mockRepo.Object, new InactivityPolicy(TimeSpan.FromDays(14)));
        var result = await controller.GetMemberStatus(memberId);

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        mockRepo.Verify(r => r.GetLastActivity(memberId), Times.Once);
    }

    // Tester at gyldig POST aktivitet gemmes én gang og giver 201 Created
    [TestMethod]
    public void RegisterActivity_ValidRequest_ReturnsCreated()
    {
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        var controller = new ActivitiesController(mockRepo.Object, new InactivityPolicy(TimeSpan.FromDays(14)));

        var result = controller.RegisterActivity(new RegisterActivityRequest(memberId, "Fitness"));

        var created = result as CreatedResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(201, created.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(memberId, It.IsAny<DateTime>()), Times.Once);
    }

    // Tester at ugyldigt MemberId afvises med 400 Bad Request og aldrig gemmes
    [TestMethod]
    public void RegisterActivity_EmptyMemberId_ReturnsBadRequest()
    {
        var mockRepo = new Mock<IActivityRepository>();
        var controller = new ActivitiesController(mockRepo.Object, new InactivityPolicy(TimeSpan.FromDays(14)));

        var result = controller.RegisterActivity(new RegisterActivityRequest(Guid.Empty, "Fitness"));

        var badRequest = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequest);
        Assert.AreEqual(400, badRequest.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(It.IsAny<Guid>(), It.IsAny<DateTime>()), Times.Never);
    }

    // Tester med Moq at RabbitMQ-eventet bliver sendt, når et medlem har været inaktivt i 15 dage
    [TestMethod]
    public async Task GetMemberStatus_InactiveMember_PublishesEvent()
    {
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        mockRepo.Setup(r => r.GetLastActivity(memberId)).Returns(DateTime.UtcNow.AddDays(-15));
        var mockPublisher = new Mock<IInactivityEventPublisher>();

        var controller = new ActivitiesController(mockRepo.Object, new InactivityPolicy(TimeSpan.FromDays(14)), mockPublisher.Object);
        await controller.GetMemberStatus(memberId);

        // Bekræfter at PublishMemberInactiveAsync blev kaldt præcis 1 gang med >= 14 dage
        mockPublisher.Verify(p => p.PublishMemberInactiveAsync(memberId, It.Is<int>(d => d >= 14)), Times.Once);
    }
}