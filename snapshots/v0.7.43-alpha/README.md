# v0.7.43-alpha

Status: SOURCE READY / LOCAL BUILD + GOLDEN DEER PREFLIGHT PENDING

Real v0.7.42 result:
- static anchors 3/9 top-1, 9/9 top-3;
- median direct-anchor rotation error 0.0112929 deg;
- all 104 alternates have static rotations;
- rotation-only assignment remains ambiguous (10 assigned-nearest, 54 ambiguous);
- 103/104 alternates also have static position evidence.

v0.7.43 combines static position + static rotation using anchor-calibrated rank fusion and a 104x104 one-to-one Hungarian assignment.

No mapping is promoted.
Hierarchy remains diagnostic-only until alternate parent semantics are proven.
Production RSC7 bake remains blocked.

ZIP SHA-256:
`8195cccd358e03ec61830ae5a13c41e25118b918db47ba69befc8361c5dd289d`

Patch SHA-256:
`645d52704dc6e85b7e84fd909b5de4da8f187bdbdbcbfc41dfa27b33e88e65fe`
