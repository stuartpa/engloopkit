import pytest

from slots import apply


def test_freed_slot_can_be_reused():
    occupied = apply(apply(0, "reserve"), "reserve")
    with pytest.raises(ValueError, match="full"):
        apply(occupied, "reserve")
    assert apply(apply(occupied, "release"), "reserve") == 2
