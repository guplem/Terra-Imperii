"""The few parts of `mathutils` that `kit/mesh.py` needs. The real one comes only with Blender, and CI has no Blender."""

import math
import sys
import types


class Vector(tuple):
    x, y, z = (property(lambda self, i=i: self[i]) for i in range(3))
    length = property(lambda self: math.sqrt(self.dot(self)))

    def __add__(self, other):
        return Vector(a + b for a, b in zip(self, other))

    def __sub__(self, other):
        return Vector(a - b for a, b in zip(self, other))

    def __mul__(self, size):
        return Vector(a * size for a in self)

    def dot(self, other):
        return sum(a * b for a, b in zip(self, other))

    def cross(self, other):
        (a, b, c), (d, e, f) = self, other
        return Vector((b * f - c * e, c * d - a * f, a * e - b * d))

    def normalized(self):
        return self * (1 / self.length) if self.length else self


class Matrix:
    """Only the one that moves nothing."""

    @staticmethod
    def Identity(_):
        return Matrix()

    def to_3x3(self):
        return self

    def __matmul__(self, other):
        return other


def install():
    sys.modules.setdefault("mathutils", types.SimpleNamespace(Vector=Vector, Matrix=Matrix))
