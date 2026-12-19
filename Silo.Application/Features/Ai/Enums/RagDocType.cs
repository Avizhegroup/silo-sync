namespace Silo.Application;
/// <summary>Mirrors the document type categories supported by the Silo AI RAG API.</summary>
public enum RagDocType
{
    GeneralChat = 0,
    Report = 1,
    ImageOCR = 2,
    PageAgent = 3,
    Support = 4,
    ImageGeneration = 5,
    ImageAnalysis = 6,

    /// <summary>Kept for existing callers; same value as <see cref="ImageOCR"/>.</summary>
    Image = ImageOCR
}
