# v0.7.44-alpha — compile hotfix

Status: SOURCE READY / OWNER BUILD RETEST PENDING

Fixes only the two v0.7.43 compile errors caused by two local helpers sharing the name `PositionDistance`.

- Vector4/BoneIR helper remains `PositionDistance`.
- Vector4/Vector4 helper is renamed `VectorPositionDistance`.
- The one pairwise static-position call is updated.

Combined static transform solver behavior is otherwise unchanged.

ZIP SHA-256:
`ba15f7ced6eca2efa7eb6826f2ed8501999a9b02e6196d79c0a8a734c689ac81`

Patch SHA-256:
`90c64ee491b924a870a05333844d3e5d8e98cc936bcd823e1094753b3d1d3ded`
