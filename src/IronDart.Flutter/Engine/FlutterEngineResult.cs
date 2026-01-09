namespace IronDart.Flutter.Engine;

/// <summary>
/// Result codes returned by Flutter engine API functions.
/// </summary>
public enum FlutterEngineResult
{
    /// <summary>
    /// The operation was successful.
    /// </summary>
    Success = 0,
    
    /// <summary>
    /// The arguments passed to the API were invalid.
    /// </summary>
    InvalidArguments = 1,
    
    /// <summary>
    /// The library version does not match.
    /// </summary>
    InvalidLibraryVersion = 2,
    
    /// <summary>
    /// An internal error occurred in the Flutter engine.
    /// </summary>
    InternalInconsistency = 3,
}
