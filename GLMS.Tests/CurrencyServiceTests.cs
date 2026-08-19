using Global_Logistics_Management_System.Services;
using Global_Logistics_Management_System.Services.ExchangeRates;
using Moq;
using Moq.Protected;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace GLMS.Tests
{
    public class CurrencyServiceTests
    {
        [Fact]
        public async Task GetZarCostAsync_CalculatesCorrectlyOnSuccess()
        {
            // Arrange: mock HTTP so ApiExchangeRateProvider returns ZAR = 20
            var responseContent = "{\"rates\": {\"ZAR\": 20.0}}";
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(responseContent)
                });

            var httpClient = new HttpClient(handlerMock.Object);
            var factory = new ExchangeRateProviderFactory(httpClient);
            var currencyService = new CurrencyService(factory);

            // Act
            var zarCost = await currencyService.GetZarCostAsync(100m);

            // Assert
            Assert.Equal(2000m, zarCost); // 100 USD * 20.0 ZAR rate
        }

        [Fact]
        public async Task GetZarCostAsync_UsesFallbackRateOnError()
        {
            // Arrange: API fails; composite falls back to fixed 19.5
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.InternalServerError
                });

            var httpClient = new HttpClient(handlerMock.Object);
            var factory = new ExchangeRateProviderFactory(httpClient);
            var currencyService = new CurrencyService(factory);

            // Act
            var zarCost = await currencyService.GetZarCostAsync(100m);

            // Assert
            Assert.Equal(1950m, zarCost); // 100 USD * 19.5 fallback rate
        }
    }
}
