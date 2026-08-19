using Global_Logistics_Management_System.Data;
using Global_Logistics_Management_System.Models;
using Global_Logistics_Management_System.Repositories;
using Global_Logistics_Management_System.Services;
using Global_Logistics_Management_System.Services.ExchangeRates;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GLMS.Tests
{
    public class WorkflowTests
    {
        [Fact]
        public async Task CreateServiceRequestAsync_ThrowsException_IfContractIsExpired()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<GLMSDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            using (var context = new GLMSDbContext(options))
            {
                var client = new Client { Id = 1, Name = "Test Client", Region = "Test", ContactDetails = "123" };
                var contract = new Contract
                {
                    Id = 1,
                    ClientId = 1,
                    Status = "Expired",
                    StartDate = DateTime.Now.AddDays(-10),
                    EndDate = DateTime.Now.AddDays(-1),
                    ServiceLevel = "Standard"
                };

                context.Clients.Add(client);
                context.Contracts.Add(contract);
                await context.SaveChangesAsync();

                var requestRepo = new ServiceRequestRepository(context);
                var contractRepo = new ContractRepository(context);

                var factoryMock = new Mock<IExchangeRateProviderFactory>();
                var providerMock = new Mock<IExchangeRateProvider>();
                providerMock
                    .Setup(p => p.TryGetUsdToZarRateAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(19.5m);
                factoryMock.Setup(f => f.Create()).Returns(providerMock.Object);
                var currencyService = new CurrencyService(factoryMock.Object);

                var service = new ServiceRequestService(requestRepo, contractRepo, currencyService);

                var newRequest = new ServiceRequest
                {
                    ContractId = 1,
                    Description = "Test",
                    CostUSD = 100,
                    Status = "Pending"
                };

                // Act & Assert
                var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateServiceRequestAsync(newRequest));
                Assert.Equal("Cannot create service request. Associated contract is Expired or OnHold.", ex.Message);
            }
        }
    }
}
