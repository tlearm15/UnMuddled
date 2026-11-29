using System;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;


namespace GroupProject.Services;

/// <summary>
/// JM- A simple struct to hold geocode coordinates (latitude and longitude).
/// </summary>
/// <param name="Latitude">The latitude as a double.</param>
/// <param name="Longitude">The longitude as a double.</param>
public readonly record struct GeocodeCoordinates (double Latitude, double Longitude);

public interface IGeocodeService
{
    /// <summary>
    /// JM: Geocodes a location string, which can be a UK postcode or a town/city name.
    /// </summary>
    /// <param name="location"> The location to geocode. </param>
    /// <param name="cancellationToken"> A token to cancel the operation. </param>
    /// <returns>The geocode coordinates, or null if not found.</returns>
    Task<GeocodeCoordinates?> GeocodeLocationAsync(string location, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// JM: Gets the geocode coordinates for a given UK postcode. FIX: This method should handle both full postcodes and outcodes (the outward part of a postcode), previously needed exact match for postcode.
    /// </summary>
    /// <param name="postcode">The UK postcode to look up.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The geocode coordinates, or null if not found.</returns>
    Task<GeocodeCoordinates?> GetCoordinatesFromPostcodeAsync(string postcode, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// JM: Gets the geocode coordinates for a given town or city name in the UK. This method uses the Nominatim API to look up the location.
    /// </summary>
    /// <param name="town"> The name of the town or city. </param>
    /// <param name="cancellationToken"> A token to cancel the operation. </param>
    /// <returns>The geocode coordinates, or null if not found.</returns>
    Task<GeocodeCoordinates?> GetCoordinatesFromTownAsync(string town, CancellationToken cancellationToken = default);
}



public class GeocodeService(HttpClient httpClient) : IGeocodeService
{
    
    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

    /// <summary>
    /// JM - A regex pattern to validate UK postcodes. This regex checks for the general structure of UK postcodes, 
    /// including the outward and inward codes, and allows for optional whitespace between them.
    /// </summary>
    private static readonly Regex FullUkPostcodeRegex = new(
        @"^(?:(?:[A-PR-UWYZ][0-9]{1,2}|[A-PR-UWYZ][A-HK-Y][0-9]{1,2}|[A-PR-UWYZ][0-9][A-HJKSTUW]|[A-PR-UWYZ][A-HK-Y][0-9][ABEHMNPRV-Y])\s?[0-9][ABD-HJLNP-UW-Z]{2}|GIR 0AA)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
        // TimeSpan.FromMilliseconds(100)
    );
    
    /// <summary>
    /// JM - A regex pattern to validate UK outcodes (the outward part of a postcode).
    /// This regex checks for the general structure of UK outcodes,
    /// which consist of one or two letters followed by one or two digits, and optionally a letter.
    /// </summary>
    private static readonly Regex OutcodeUkPostcodeRegex = new(
        @"^(?:[A-PR-UWYZ][0-9]{1,2}|[A-PR-UWYZ][A-HK-Y][0-9]{1,2}|[A-PR-UWYZ][0-9][A-HJKSTUW]|[A-PR-UWYZ][A-HK-Y][0-9][ABEHMNPRV-Y])$", 
        RegexOptions.IgnoreCase | RegexOptions.Compiled
        // TimeSpan.FromMilliseconds(100)
        
    );

    /// <summary>
    /// JM - Geocodes a location string, which can be a UK postcode or a town/city name.
    /// </summary>
    /// <param name="location"> The location to geocode. </param>
    /// <param name="cancellationToken"> A token to cancel the operation. </param>
    /// <returns>The geocode coordinates, or null if not found.</returns>
    public async Task<GeocodeCoordinates?> GeocodeLocationAsync(string location, CancellationToken cancellationToken = default)
    {
        // jm: check if the location is null or whitespace, and return null if it is
        if (string.IsNullOrWhiteSpace(location))
        {
            return null;
        }
        
        // jm: trim the location string to remove leading and trailing whitespace
        string locationTrimmed = location.Trim();

        // jm: check if the trimmed location matches either the full UK postcode regex or the outcode regex
        if (FullUkPostcodeRegex.IsMatch(locationTrimmed) || OutcodeUkPostcodeRegex.IsMatch(locationTrimmed))
        {
            // jm: if it matches, attempt to get coordinates from the postcode
            var coordinates = await GetCoordinatesFromPostcodeAsync(locationTrimmed, cancellationToken);
            
            // jm: if coordinates are found, return them
            if (coordinates.HasValue)
            {
                return coordinates.Value;
            }
        }
        // jm: if it doesn't match a postcode or if no coordinates were found, attempt to geocode the location as a town/city
        return await GetCoordinatesFromTownAsync(locationTrimmed, cancellationToken);
    }
    

    public async Task<GeocodeCoordinates?> GetCoordinatesFromPostcodeAsync(string postcode, CancellationToken cancellationToken = default)
    {
        // jm: check if the postcode is null or empty, and return null if it is
        // (Will change this in future to throw a custom exception for better error handling)
        if (string.IsNullOrEmpty(postcode))
        {
            return null;
        }
        // jm: normalize the postcode by removing whitespace and converting to uppercase
        string normalizedPostcode = postcode.Trim().Replace(" ", string.Empty).ToUpperInvariant();
        
        // jm: determine the appropriate URL for the postcode lookup based on whether it's a full postcode or an outcode
        // jm: postcodes.io API has different endpoints for full postcodes and outcodes, route the request accordingly
        string endpoint = OutcodeUkPostcodeRegex.IsMatch(normalizedPostcode)
            ? $"https://api.postcodes.io/outcodes/{Uri.EscapeDataString(normalizedPostcode)}"
            : $"https://api.postcodes.io/postcodes/{Uri.EscapeDataString(normalizedPostcode)}";
        
        // jm: make the HTTP GET request to the postcode lookup URL
        using HttpResponseMessage response = await httpClient.GetAsync(endpoint, cancellationToken);
        
        // jm: if the response status code is 404 (Not Found), return null to indicate that the postcode was not found
        // (will change this in future to throw a custom exception for better error handling)
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        response.EnsureSuccessStatusCode();

        // jm: read the response content as JSON and deserialize it into a PostcodesIoResponse object
        var payload = await response.Content.ReadFromJsonAsync<PostcodesIoResponse>(
            cancellationToken: cancellationToken);

        // jm: check if the payload contains valid latitude and longitude values, and if they are within valid coordinate ranges
        if (payload?.Result is { Latitude: { } lat, Longitude: { } lng } &&
            IsValidCoordinate(lat, lng))
        {
            return new GeocodeCoordinates(lat, lng);
        }

        // jm: if the payload is null or does not contain valid coordinates, return null
        // (Will change this in future to throw a custom exception for better error handling)
        return null;
    }

   
    public async Task<GeocodeCoordinates?> GetCoordinatesFromTownAsync(string town, CancellationToken cancellationToken = default)
    {
        // jm: check if the town is null or empty, and return null if it is
        if (string.IsNullOrEmpty(town))
        {
            return await Task.FromResult<GeocodeCoordinates?>(null);
        }

        
        string encodedTown = Uri.EscapeDataString(town.Trim());
        string endpoint = $"https://nominatim.openstreetmap.org/search?q={encodedTown}&countrycodes=gb&format=json&limit=1";
        
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.UserAgent.ParseAdd("UnMuddledRecyclingApp/1.0 (admin@unmuddled.com)");
        request.Headers.Accept.ParseAdd("application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        
        var results = await response.Content.ReadFromJsonAsync<List<NominatimResult>>(cancellationToken: cancellationToken);
        
        var firstResult = results is { Count: > 0 } ? results[0] : null;
        if (firstResult is null)
        {
            return null;
        }

        if (double.TryParse(firstResult.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) &&
            double.TryParse(firstResult.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out double lng) &&
            IsValidCoordinate(lat, lng))
        {
            return new GeocodeCoordinates(lat, lng);
        }

        return null;
    }

    // jm: helper method to validate if the latitude and longitude are within valid ranges
    private static bool IsValidCoordinate(double lat, double lng) =>
        lat is >= -90.0 and <= 90.0 && lng is >= -180.0 and <= 180.0;
    
    
    #region API Response Models
    
    // jm: represents the top-level response object from the postcodes.io API, contains result object with the latitude & longitude
    private sealed class PostcodesIoResponse
    {
        // [JsonPropertyName("status")]
        // public int Status { get; set; }

        [JsonPropertyName("result")]
        public PostcodesIoResult? Result { get; set; }
    }
    
    // jm: represents the result object in the postcodes.io API response, contains latitude & longitude of the postcode
    private sealed class PostcodesIoResult
    {
        [JsonPropertyName("latitude")]
        public double? Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double? Longitude { get; set; }
    }
    
    // jm: represents the result object in the nominatim API response, contains latitude & longitude of the location
    private sealed class NominatimResult
    {
        [JsonPropertyName("lat")]
        public string? Lat { get; set; }

        [JsonPropertyName("lon")]
        public string? Lon { get; set; }
    }
    
    #endregion
}


