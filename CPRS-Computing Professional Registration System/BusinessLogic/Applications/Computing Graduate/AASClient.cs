using System.Net.Http.Json;
using System.Text.Json;
using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;

namespace CPRS_Business_Logic.ApiInfrastructure.Client
{
    public sealed class AASClient
    {
        private static readonly HttpClient SharedHttpClient = new();
        private static readonly Uri VerificationUri = new("http://10.72.6.7:9001/api/CPRS/getStudentRegistrationInfo");
        private readonly HttpClient _httpClient;

        public AASClient() : this(SharedHttpClient) { }

        public AASClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public AASStudentVerificationResponseDTO AccreditStatusForCG(AASStudentVerificationQueryDTO model)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, VerificationUri)
            {
                Content = JsonContent.Create(model)
            };
            using var response = _httpClient.Send(request);
            response.EnsureSuccessStatusCode();

            var responseJson = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return JsonSerializer.Deserialize<AASStudentVerificationResponseDTO>(responseJson)
                ?? throw new InvalidOperationException("AAS returned an empty accreditation response.");
        }
    }
}
