using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

internal sealed record SaveJob(SvgSource Source, SvgPoint Hotspot);
