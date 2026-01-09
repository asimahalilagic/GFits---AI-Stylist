using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application.MultiAlgorithmRecommendation;

/// <summary>
/// Rule-based outfit matching enforcing fashion rules such as fit balance,
/// formality consistency, and seasonal compatibility.
/// </summary>
public sealed class RuleBasedRecommendationAlgorithm : IRecommendationAlgorithm
{
    private readonly IUserFeedbackRepository? _feedbackRepository;

    public string AlgorithmName => "Rule-Based Matching";
    public double Weight => 0.2; // Reduced slightly to give more weight to color and user preferences

    public RuleBasedRecommendationAlgorithm(IUserFeedbackRepository? feedbackRepository = null)
    {
        _feedbackRepository = feedbackRepository;
    }

    public Task<RecommendationResult> ScoreProductsAsync(
        IReadOnlyList<Product> products,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context,
        CancellationToken cancellationToken = default)
    {
        var scores = new Dictionary<Guid, ProductScore>();

        foreach (var product in products)
        {
            var (score, rules, violations) = EvaluateFashionRules(product, seedProduct, userProfile, context);
            var explanation = BuildRuleExplanation(product, rules, violations, score);
            
            scores[product.Id] = new ProductScore(
                product.Id,
                score,
                explanation,
                new Dictionary<string, object>
                {
                    { "AppliedRules", rules },
                    { "Violations", violations },
                    { "FormalityLevel", GetFormalityLevel(product) },
                    { "FitType", GetFitType(product) }
                });
        }

        return Task.FromResult(new RecommendationResult(AlgorithmName, scores, Weight));
    }

    private (double score, List<string> rules, List<string> violations) EvaluateFashionRules(
        Product product,
        Product? seedProduct,
        UserProfile? userProfile,
        RecommendationContext context)
    {
        var rules = new List<string>();
        var violations = new List<string>();
        double score = 1.0;
        double penalty = 0.15;
        double criticalPenalty = 0.8; // Severe penalty for incompatible combinations

        // CRITICAL RULE 0: Category Incompatibility - Strict rules for incompatible categories
        if (seedProduct != null)
        {
            var seedCategory = seedProduct.Category.ToLowerInvariant();
            var productCategory = product.Category.ToLowerInvariant();
            
            // Check for learned incompatible combinations from user feedback
            var incompatibleCombinations = GetLearnedIncompatibleCombinations().ToList();
            
            // Check category incompatibility from learned patterns
            if (incompatibleCombinations.Any(c => 
                (c.Item1 == seedCategory && c.Item2 == productCategory) ||
                (c.Item1 == productCategory && c.Item2 == seedCategory)))
            {
                violations.Add($"LEARNED RULE: {seedCategory} and {productCategory} are incompatible (learned from user feedback)");
                score -= criticalPenalty;
            }
            
            // Check style tag incompatibility from learned patterns
            var seedStyles = seedProduct.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
            var productStyles = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
            
            foreach (var seedStyle in seedStyles)
            {
                foreach (var productStyle in productStyles)
                {
                    if (incompatibleCombinations.Any(c => 
                        (c.Item1 == seedStyle && c.Item2 == productStyle) ||
                        (c.Item1 == productStyle && c.Item2 == seedStyle)))
                    {
                        violations.Add($"LEARNED RULE: {seedStyle} and {productStyle} styles are incompatible (learned from user feedback)");
                        score -= criticalPenalty;
                    }
                }
            }
            
            // Check for specific incompatible combinations (Joggers + Elegant, Sport + Formal, etc.)
            var seedName = seedProduct.Name.ToLowerInvariant();
            var productName = product.Name.ToLowerInvariant();
            
            // Joggers/Sport + Elegant/Formal incompatibility
            if ((seedName.Contains("jogger") || seedStyles.Any(s => s.Contains("sport") || s.Contains("athletic"))) &&
                (productStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || productName.Contains("elegant") || productName.Contains("formal")))
            {
                violations.Add($"CRITICAL: Sport/Casual items (like Joggers) cannot be paired with Elegant/Formal items");
                score -= criticalPenalty;
            }
            if ((productName.Contains("jogger") || productStyles.Any(s => s.Contains("sport") || s.Contains("athletic"))) &&
                (seedStyles.Any(s => s.Contains("elegant") || s.Contains("formal")) || seedName.Contains("elegant") || seedName.Contains("formal")))
            {
                violations.Add($"CRITICAL: Sport/Casual items (like Joggers) cannot be paired with Elegant/Formal items");
                score -= criticalPenalty;
            }
            
            // Dresses are complete outfits - cannot be paired with Tops or Bottoms
            if (seedCategory.Contains("dress") && (productCategory.Contains("top") || productCategory.Contains("bottom") || productCategory.Contains("pant") || productCategory.Contains("jean") || productCategory.Contains("skirt")))
            {
                violations.Add($"CRITICAL: Dresses cannot be paired with {productCategory} - dresses are complete outfits");
                score -= criticalPenalty;
            }
            else if (productCategory.Contains("dress") && (seedCategory.Contains("top") || seedCategory.Contains("bottom") || seedCategory.Contains("pant") || seedCategory.Contains("jean") || seedCategory.Contains("skirt")))
            {
                violations.Add($"CRITICAL: {productCategory} cannot be paired with {seedCategory} - dresses are complete outfits");
                score -= criticalPenalty;
            }
            
            // Jumpsuits/Rompers are also complete outfits
            if ((seedCategory.Contains("jumpsuit") || seedCategory.Contains("romper")) && 
                (productCategory.Contains("top") || productCategory.Contains("bottom") || productCategory.Contains("pant") || productCategory.Contains("jean") || productCategory.Contains("skirt")))
            {
                violations.Add($"CRITICAL: Jumpsuits/Rompers cannot be paired with {productCategory}");
                score -= criticalPenalty;
            }
            else if ((productCategory.Contains("jumpsuit") || productCategory.Contains("romper")) && 
                     (seedCategory.Contains("top") || seedCategory.Contains("bottom") || seedCategory.Contains("pant") || seedCategory.Contains("jean") || seedCategory.Contains("skirt")))
            {
                violations.Add($"CRITICAL: {productCategory} cannot be paired with {seedCategory}");
                score -= criticalPenalty;
            }
        }

        // Rule 1: Fit Balance - don't pair loose with loose or tight with tight
        if (seedProduct != null)
        {
            var seedFit = GetFitType(seedProduct);
            var productFit = GetFitType(product);
            if (seedFit == productFit && seedFit != "regular")
            {
                violations.Add($"Both items are {seedFit} fit - may lack balance");
                score -= penalty;
            }
            else if (seedFit != productFit)
            {
                rules.Add("Fit balance: Complementary fit types create visual harmony");
            }
        }

        // Rule 2: Formality Consistency
        if (seedProduct != null)
        {
            var seedFormality = GetFormalityLevel(seedProduct);
            var productFormality = GetFormalityLevel(product);
            var formalityDiff = Math.Abs(seedFormality - productFormality);
            
            if (formalityDiff <= 1)
            {
                rules.Add($"Formality consistency: Both items are {GetFormalityName(seedFormality)} level");
            }
            else if (formalityDiff == 2)
            {
                rules.Add($"Formality mix: {GetFormalityName(Math.Min(seedFormality, productFormality))} with {GetFormalityName(Math.Max(seedFormality, productFormality))}");
                score -= penalty * 0.5;
            }
            else
            {
                violations.Add($"Formality mismatch: {GetFormalityName(seedFormality)} with {GetFormalityName(productFormality)}");
                score -= penalty;
            }
        }

        // Rule 3: Seasonal Compatibility
        if (!string.IsNullOrWhiteSpace(context.Season))
        {
            var seasonMatch = EvaluateSeasonalCompatibility(product, context.Season);
            if (seasonMatch.isCompatible)
            {
                rules.Add($"Seasonal compatibility: Appropriate for {context.Season}");
            }
            else
            {
                violations.Add($"Seasonal mismatch: May not be suitable for {context.Season}");
                score -= penalty * 0.8;
            }
        }

        // Rule 4: Occasion Appropriateness
        if (!string.IsNullOrWhiteSpace(context.Occasion))
        {
            var occasionMatch = EvaluateOccasionAppropriateness(product, context.Occasion);
            if (occasionMatch)
            {
                rules.Add($"Occasion-appropriate: Suitable for {context.Occasion}");
            }
            else
            {
                violations.Add($"May not be appropriate for {context.Occasion}");
                score -= penalty * 0.6;
            }
        }

        // Rule 5: Category Completeness (for outfit building)
        if (seedProduct != null)
        {
            var categories = new[] { seedProduct.Category, product.Category };
            var hasTops = categories.Any(c => c.Equals("Tops", StringComparison.OrdinalIgnoreCase) ||
                                            c.Equals("Dresses", StringComparison.OrdinalIgnoreCase));
            var hasBottoms = categories.Any(c => c.Equals("Bottoms", StringComparison.OrdinalIgnoreCase) ||
                                               c.Equals("Dresses", StringComparison.OrdinalIgnoreCase));
            
            if (hasTops && hasBottoms)
            {
                rules.Add("Outfit completeness: Includes both top and bottom elements");
            }
        }

        score = Math.Max(0.0, Math.Min(1.0, score)); // Clamp between 0 and 1

        return (score, rules, violations);
    }

    private string GetFitType(Product product)
    {
        var name = product.Name.ToLowerInvariant();
        var category = product.Category.ToLowerInvariant();
        
        if (name.Contains("loose") || name.Contains("oversized") || name.Contains("relaxed"))
            return "loose";
        if (name.Contains("tight") || name.Contains("slim") || name.Contains("fitted") || name.Contains("skinny"))
            return "tight";
        if (name.Contains("regular") || name.Contains("classic"))
            return "regular";
        
        // Default based on category
        if (category.Contains("outerwear") || category.Contains("jacket"))
            return "regular";
        
        return "regular";
    }

    private int GetFormalityLevel(Product product)
    {
        // 1 = Casual, 2 = Smart Casual, 3 = Business Casual, 4 = Business, 5 = Formal
        
        var styleTags = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
        var category = product.Category.ToLowerInvariant();
        
        if (styleTags.Any(t => t.Contains("formal") || t.Contains("elegant") || t.Contains("evening")))
            return 5;
        if (styleTags.Any(t => t.Contains("business") || t.Contains("professional")))
            return 4;
        if (styleTags.Any(t => t.Contains("smart casual") || t.Contains("business casual")))
            return 3;
        if (styleTags.Any(t => t.Contains("casual") || t.Contains("streetwear") || t.Contains("athleisure")))
            return 1;
        if (category.Contains("suit") || category.Contains("blazer"))
            return 4;
        
        return 2; // Default to smart casual
    }

    private string GetFormalityName(int level)
    {
        return level switch
        {
            1 => "casual",
            2 => "smart casual",
            3 => "business casual",
            4 => "business",
            5 => "formal",
            _ => "casual"
        };
    }

    private (bool isCompatible, string reason) EvaluateSeasonalCompatibility(Product product, string season)
    {
        var seasonLower = season.ToLowerInvariant();
        var productName = product.Name.ToLowerInvariant();
        var category = product.Category.ToLowerInvariant();
        var trendTags = product.TrendTags.Select(t => t.Value.ToLowerInvariant()).ToList();
        
        // Check trend tags for season
        if (trendTags.Any(t => t.Contains(seasonLower)))
            return (true, $"Designed for {season}");

        // Category-based rules
        if (seasonLower.Contains("spring") || seasonLower.Contains("summer"))
        {
            if (category.Contains("outerwear") && !category.Contains("light") && 
                !productName.Contains("light") && !productName.Contains("spring") && !productName.Contains("summer"))
                return (false, "Heavy outerwear not ideal for warm seasons");
        }
        else if (seasonLower.Contains("fall") || seasonLower.Contains("autumn") || seasonLower.Contains("winter"))
        {
            if (category.Contains("shorts") || (category.Contains("tops") && productName.Contains("tank")))
                return (false, "Summer items not suitable for cold seasons");
        }

        return (true, "Seasonally appropriate");
    }

    private bool EvaluateOccasionAppropriateness(Product product, string occasion)
    {
        var occasionLower = occasion.ToLowerInvariant();
        var styleTags = product.StyleTags.Select(t => t.Value.ToLowerInvariant()).ToList();
        var formality = GetFormalityLevel(product);
        
        if (occasionLower.Contains("work") || occasionLower.Contains("office") || occasionLower.Contains("business"))
            return formality >= 3;
        
        if (occasionLower.Contains("formal") || occasionLower.Contains("wedding") || occasionLower.Contains("gala"))
            return formality >= 4;
        
        if (occasionLower.Contains("casual") || occasionLower.Contains("weekend") || occasionLower.Contains("everyday"))
            return formality <= 2;
        
        if (occasionLower.Contains("party") || occasionLower.Contains("night"))
            return styleTags.Any(t => t.Contains("party") || t.Contains("evening") || t.Contains("night"));
        
        return true; // Default: appropriate
    }

    private string BuildRuleExplanation(
        Product product,
        List<string> rules,
        List<string> violations,
        double score)
    {
        if (rules.Count == 0 && violations.Count == 0)
            return "No specific fashion rules applied";

        var parts = new List<string>();
        
        if (rules.Count > 0)
            parts.Add($"Rules: {string.Join("; ", rules.Take(2))}");
        
        if (violations.Count > 0 && score < 0.7)
            parts.Add($"Note: {violations.First()}");

        return parts.Count > 0 ? string.Join(". ", parts) : "Rule-based evaluation passed";
    }

    /// <summary>
    /// Extracts learned incompatible combinations from user feedback comments.
    /// This allows the AI to learn from user feedback about what doesn't go together.
    /// </summary>
    private IEnumerable<(string, string)> GetLearnedIncompatibleCombinations()
    {
        if (_feedbackRepository == null)
            return Enumerable.Empty<(string, string)>();

        var incompatiblePairs = new HashSet<(string, string)>();

        try
        {
            // Get all negative feedback (Disliked or low rating)
            var allFeedback = _feedbackRepository.GetAllAsync(CancellationToken.None).GetAwaiter().GetResult();
            var negativeFeedback = allFeedback.Where(f => 
                f.Type == FeedbackType.Disliked || 
                f.Rating <= 2);

            foreach (var feedback in negativeFeedback)
            {
                if (string.IsNullOrWhiteSpace(feedback.Comment))
                    continue;

                var comment = feedback.Comment.ToLowerInvariant();
                
                // Extract incompatible combinations from comment
                // Multi-language support: Bosnian/Croatian/Serbian and English
                // Patterns: "X ne ide uz Y", "X doesn't go with Y", "X i Y ne idu zajedno", etc.
                var patterns = new[]
                {
                    // Bosnian/Croatian/Serbian patterns
                    @"(\w+)\s+ne\s+ide\s+(?:uz|sa|s)\s+(\w+)",  // "X ne ide uz Y"
                    @"(\w+)\s+i\s+(\w+)\s+ne\s+idu\s+(?:zajedno|skupa)",  // "X i Y ne idu zajedno"
                    @"(\w+)\s+se\s+ne\s+slaze\s+(?:sa|s)\s+(\w+)",  // "X se ne slaže sa Y"
                    @"(\w+)\s+ne\s+pasuje\s+(?:uz|sa|s)\s+(\w+)",  // "X ne pašuje uz Y"
                    @"(\w+)\s+ne\s+odgovara\s+(?:uz|sa|s)\s+(\w+)",  // "X ne odgovara uz Y"
                    
                    // English patterns
                    @"(\w+)\s+(?:doesn'?t|does\s+not)\s+go\s+with\s+(\w+)",  // "X doesn't go with Y"
                    @"(\w+)\s+and\s+(\w+)\s+(?:don'?t|do\s+not)\s+(?:go|match)",  // "X and Y don't go/match"
                    @"(\w+)\s+(?:doesn'?t|does\s+not)\s+match\s+with\s+(\w+)",  // "X doesn't match with Y"
                    @"(\w+)\s+is\s+incompatible\s+with\s+(\w+)",  // "X is incompatible with Y"
                    @"(\w+)\s+and\s+(\w+)\s+are\s+incompatible",  // "X and Y are incompatible"
                    
                    // Universal patterns
                    @"(\w+)\s+(?:ne\s+ide|doesn'?t\s+go|not\s+go|incompatible|doesn'?t\s+match)\s+(?:uz|with|and|sa|s)\s+(\w+)",
                    @"(\w+)\s+(?:and|i)\s+(\w+)\s+(?:don'?t|ne)\s+(?:go|ide|match|idu)"
                };

                foreach (var pattern in patterns)
                {
                    var matches = System.Text.RegularExpressions.Regex.Matches(comment, pattern);
                    foreach (System.Text.RegularExpressions.Match match in matches)
                    {
                        if (match.Groups.Count >= 3)
                        {
                            var item1 = match.Groups[1].Value.Trim();
                            var item2 = match.Groups[2].Value.Trim();
                            if (!string.IsNullOrEmpty(item1) && !string.IsNullOrEmpty(item2))
                            {
                                // Normalize: sort to avoid duplicates
                                var pair = item1.CompareTo(item2) < 0 
                                    ? (item1, item2) 
                                    : (item2, item1);
                                incompatiblePairs.Add(pair);
                            }
                        }
                    }
                }

                // Also check for common incompatible pairs mentioned in comments
                if (comment.Contains("jogger") && comment.Contains("elegant"))
                    incompatiblePairs.Add(("jogger", "elegant"));
                if (comment.Contains("sport") && comment.Contains("elegant"))
                    incompatiblePairs.Add(("sport", "elegant"));
                if (comment.Contains("sport") && comment.Contains("formal"))
                    incompatiblePairs.Add(("sport", "formal"));
                if (comment.Contains("casual") && comment.Contains("formal"))
                    incompatiblePairs.Add(("casual", "formal"));
            }
        }
        catch
        {
            // If feedback repository is not available, return empty
            return Enumerable.Empty<(string, string)>();
        }

        return incompatiblePairs;
    }
}
