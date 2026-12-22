# Component boundary

Would this code be useful **unchanged** in an unrelated product? If yes, give
it a small domain-free library or module in the project's normal layout. Test
the contract directly, including invalid input. If no, keep the domain decision
in the vertical. Dependencies go from the vertical to the component, never
back. For example, counting monotonically is generic; assigning an incident
prefix is not.

Model externally observable stateful behavior across this boundary. Internal
modules still need measured coverage; they do not each need an artificial
model. Record the decision, alternatives and enforcing check in the ARCH record.
