namespace GameNewsHub.External.Igdb.Client;

public sealed class IgdbUnavailableException(Exception innerException)
    : Exception("The IGDB request could not be completed.", innerException);
