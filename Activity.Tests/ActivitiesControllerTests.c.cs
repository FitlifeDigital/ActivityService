using System.Security.Claims;
using Activity.Api.Controllers;
using Activity.Api.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace Activity.Tests;

[TestClass]
public class ActivitiesControllerTests
{
    private static ActivitiesController CreateController(
        IActivityRepository repo,
        Guid userId,
        string role,
        IInactivityEventPublisher? publisher = null)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestJwt"));
        return new ActivitiesController(repo, new InactivityPolicy(TimeSpan.FromDays(14)), publisher)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    [TestMethod]
    public async Task GetMemberStatus_CallsRepository_AndReturnsOk()
    {
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        mockRepo.Setup(r => r.GetLastActivity(memberId)).Returns(DateTime.UtcNow.AddDays(-2));

        var controller = CreateController(mockRepo.Object, memberId, "member");
        var result = await controller.GetMemberStatus(memberId);

        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        mockRepo.Verify(r => r.GetLastActivity(memberId), Times.Once);
    }

    [TestMethod]
    public void RegisterActivity_ValidRequest_ReturnsCreated()
    {
        var memberId = Guid.NewGuid();
        var mockRepo = new Mock<IActivityRepository>();
        var controller = CreateController(mockRepo.Object, memberId, "member");

        var result = controller.RegisterActivity(new RegisterActivityRequest(memberId, "Fitness"));

        var created = result as CreatedResult;
        Assert.IsNotNull(created);
        Assert.AreEqual(201, created.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(memberId, It.IsAny<DateTime>()), Times.Once);
    }

    [TestMethod]
    public void RegisterActivity_EmptyMemberId_ReturnsBadRequest()
    {
        var mockRepo = new Mock<IActivityRepository>();
        var controller = CreateController(mockRepo.Object, Guid.NewGuid(), "member");

        var result = controller.RegisterActivity(new RegisterActivityRequest(Guid.Empty, "Fitness"));

        var badRequest = result as BadRequestObjectResult;
        Assert.IsNotNull(badRequest);
        Assert.AreEqual(400, badRequest.StatusCode);
        mockRepo.Verify(r => r.SaveLastActivity(It.IsAny<Guid>(), It.IsAny<DateTime>()), Times.Never);
    }

    [TestMethod]
    public async Task GetMemberStatus_InactiveMember_PublishesEvent()
    {
        var memberId = Guid.NewGuid();
        var lastActivity = DateTime.UtcNow.AddDays(-15);
        var mockRepo = new Mock<IActivityRepository>();
        mockRepo.Setup(r => r.GetLastActivity(memberId)).Returns(lastActivity);
        var mockPublisher = new Mock<IInactivityEventPublisher>();

        var controller = CreateController(mockRepo.Object, Guid.NewGuid(), "trainer", mockPublisher.Object);
        await controller.GetMemberStatus(memberId);

        mockPublisher.Verify(p => p.PublishMemberInactiveAsync(memberId, lastActivity, It.Is<int>(d => d >= 14)), Times.Once);
    }

    [TestMethod]
    public void RegisterActivity_OtherMember_ReturnsForbid()
    {
        var mockRepo = new Mock<IActivityRepository>();
        var controller = CreateController(mockRepo.Object, Guid.NewGuid(), "member");

        var result = controller.RegisterActivity(new RegisterActivityRequest(Guid.NewGuid(), "Fitness"));

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
        mockRepo.Verify(r => r.SaveLastActivity(It.IsAny<Guid>(), It.IsAny<DateTime>()), Times.Never);
    }

    [TestMethod]
    public async Task GetMemberStatus_OtherMember_ReturnsForbid()
    {
        var mockRepo = new Mock<IActivityRepository>();
        var controller = CreateController(mockRepo.Object, Guid.NewGuid(), "member");

        var result = await controller.GetMemberStatus(Guid.NewGuid());

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }
}