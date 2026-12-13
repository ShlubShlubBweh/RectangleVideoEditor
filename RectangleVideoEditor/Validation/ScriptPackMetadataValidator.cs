
using System;
using System.Collections.Generic;
using RectangleVideoEditor.Models;

namespace RectangleVideoEditor.Validation;

public static class ScriptPackMetadataValidator
{
    public static List<string> Validate(ScriptPackMetadata? metadata)
    {
        var errors = new List<string>();

        if (metadata is null)
        {
            errors.Add("The script pack metadata is missing.");
            return errors;
        }

        if (metadata.Id == Guid.Empty)
        {
            errors.Add("The script pack ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(metadata.Name))
        {
            errors.Add("The script pack name cannot be empty.");
        }

        if (!SemanticVersionValidator.IsValid(metadata.Version))
        {
            errors.Add(
                $"The script pack version '{metadata.Version}' " +
                "is not a valid Semantic Version."
            );
        }

        if (metadata.Dependencies is null)
        {
            errors.Add("The dependencies dictionary cannot be null.");
            return errors;
        }

        foreach (var entry in metadata.Dependencies)
        {
            string alias = entry.Key;
            ScriptPackDependency? dependency = entry.Value;

            if (!LuaIdentifierValidator.IsValid(alias))
            {
                errors.Add(
                    $"The dependency alias '{alias}' is not a valid Lua identifier."
                );
            }

            if (dependency is null)
            {
                errors.Add(
                    $"The dependency '{alias}' has no dependency definition."
                );
                continue;
            }

            if (dependency.Id == Guid.Empty)
            {
                errors.Add(
                    $"The dependency '{alias}' has an empty pack ID."
                );
            }
            else if (dependency.Id == metadata.Id)
            {
                errors.Add(
                    $"The script pack cannot depend on itself (dependency '{alias}')."
                );
            }

            if (!DependencyVersionRangeParser.TryParse(
    dependency.Version,
    out _))
            {
                errors.Add(
                    $"The dependency '{alias}' has an invalid version range: " +
                    $"'{dependency.Version}'."
                );
            }

            if (dependency.DisplayName is not null &&
                string.IsNullOrWhiteSpace(dependency.DisplayName))
            {
                errors.Add(
                    $"The display name of dependency '{alias}' cannot be empty."
                );
            }
        }

        return errors;
    }
}
