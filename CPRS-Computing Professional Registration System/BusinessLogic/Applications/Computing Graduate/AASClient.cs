using System.Net.Http.Json;
using System.Text.Json;
using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;

namespace CPRS_Business_Logic.ApiInfrastructure.Client
{
    public sealed class AASClient
    {
        private readonly HttpClient _httpClient;
        private readonly Uri _verificationUri;

        public AASClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var verificationUrl = configuration["AAS:VerificationUrl"];
            if (!Uri.TryCreate(verificationUrl, UriKind.Absolute, out var verificationUri))
            {
                throw new InvalidOperationException("The AAS verification URL is missing or invalid.");
            }

            _verificationUri = verificationUri;
        }

        public async Task<AASStudentVerificationResponseDTO> AccreditStatusForCGAsync(
            AASStudentVerificationQueryDTO model,
            CancellationToken cancellationToken)
        {
            try
            {
                using var response = await _httpClient.PostAsJsonAsync(
                    _verificationUri,
                    model,
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    throw new AasVerificationException(
                        $"AAS verification service returned HTTP {(int)response.StatusCode}.");
                }

                return await response.Content.ReadFromJsonAsync<AASStudentVerificationResponseDTO>(
                           cancellationToken: cancellationToken)
                       ?? throw new AasVerificationException("AAS returned an empty accreditation response.");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new AasVerificationException("AAS verification timed out. Please try again later.");
            }
            catch (HttpRequestException exception)
            {
                throw new AasVerificationException("AAS verification service could not be reached.", exception);
            }
            catch (JsonException exception)
            {
                throw new AasVerificationException("AAS returned an unreadable accreditation response.", exception);
            }
        }
    }

    public sealed class AasVerificationException(string message, Exception? innerException = null)
        : Exception(message, innerException);
}
