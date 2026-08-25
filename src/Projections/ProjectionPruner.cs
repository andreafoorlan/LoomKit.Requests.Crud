using System.Linq.Expressions;

namespace LoomKit.Requests.Crud.Projections;

/// <summary>
/// Prunes a full projection expression to include only the fields listed in
/// the <paramref name="selects"/> array. The result is still an expression tree,
/// so EF Core can translate it to an optimized SQL SELECT with only the required columns.
/// </summary>
/// <remarks>
/// Supported path syntax: "Field", "Nested.Field", "Collection.Nested.Field".
/// Path matching is case-insensitive.
///
/// Three node types are handled recursively:
///   - Scalar assignment   → kept or dropped at the leaf level.
///   - Nested object       → inner MemberInitExpression is visited recursively.
///   - Collection          → Select(r => new Dto { ... }) call is visited recursively.
///
/// Limitation: positional record constructors (primary constructor parameters
/// compiled as NewExpression arguments) are not supported. Use property-initializer
/// syntax in the Projection expression instead.
/// </remarks>
public static class ProjectionPruner
{
    /// <summary>
    /// Returns a pruned copy of <paramref name="projection"/> that only includes
    /// the members reachable through <paramref name="selects"/>.
    /// If <paramref name="selects"/> is empty the original expression is returned unchanged.
    /// </summary>
    public static Expression<Func<TEntity, TDto>> Prune<TEntity, TDto>(
        Expression<Func<TEntity, TDto>> projection,
        string[] selects)
        where TDto : class
    {
        if (selects.Length == 0)
            return projection;

        var tree = BuildSelectTree(selects);
        var visitor = new PruningVisitor(tree);
        return (Expression<Func<TEntity, TDto>>)visitor.Visit(projection);
    }

    // -------------------------------------------------------------------------
    // Select tree
    // -------------------------------------------------------------------------

    private static SelectNode BuildSelectTree(string[] selects)
    {
        var root = new SelectNode();

        foreach (var select in selects)
        {
            var parts = select.Trim().Split('.');
            var current = root;

            foreach (var part in parts)
            {
                if (!current.Children.TryGetValue(part, out var child))
                {
                    child = new SelectNode();
                    current.Children[part] = child;
                }

                current = child;
            }
        }

        return root;
    }

    private sealed class SelectNode
    {
        public Dictionary<string, SelectNode> Children { get; }
            = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>No further sub-paths: include this entire binding as-is.</summary>
        public bool IsLeaf => Children.Count == 0;
    }

    // -------------------------------------------------------------------------
    // Expression visitor
    // -------------------------------------------------------------------------

    private sealed class PruningVisitor : ExpressionVisitor
    {
        private SelectNode _currentNode;

        public PruningVisitor(SelectNode root)
        {
            _currentNode = root;
        }

        /// <summary>
        /// Intercepts every MemberInitExpression (new Dto { Prop = ... }) and
        /// keeps only the bindings that appear in the current select tree node.
        /// </summary>
        protected override Expression VisitMemberInit(MemberInitExpression node)
        {
            // Safety guard: if we somehow reach a MemberInit with no active selects
            // at this level (e.g. a leaf was already handled by the parent),
            // return the node unchanged so all nested fields are included.
            if (_currentNode.IsLeaf)
                return node;

            var kept = new List<MemberBinding>(node.Bindings.Count);

            foreach (var binding in node.Bindings)
            {
                // MemberListBinding / MemberMemberBinding are rare edge cases;
                // keep them unchanged rather than risk dropping them.
                if (binding is not MemberAssignment assignment)
                {
                    kept.Add(binding);
                    continue;
                }

                var memberName = assignment.Member.Name;

                if (!_currentNode.Children.TryGetValue(memberName, out var childNode))
                    continue; // Not in selects — drop this binding.

                if (childNode.IsLeaf)
                {
                    // Leaf path (e.g. "Name"): keep the binding exactly as written.
                    kept.Add(assignment);
                }
                else
                {
                    // Intermediate path (e.g. "User" in "User.Roles.Name"):
                    // descend into the inner expression with the child node as context.
                    var saved = _currentNode;
                    _currentNode = childNode;
                    var prunedExpr = Visit(assignment.Expression);
                    _currentNode = saved;

                    kept.Add(Expression.Bind(assignment.Member, prunedExpr));
                }
            }

            return node.Update(node.NewExpression, kept);
        }
    }
}
