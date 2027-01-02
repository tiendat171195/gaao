"""Đọc FBX nhị phân → thay vài mảng số → ghi lại, mọi phần khác giữ nguyên từng byte số liệu (close_pinholes.py, trim_whiskers.py)."""
import numpy as np
from io_scene_fbx import data_types as dt, encode_bin

ADD = {dt.INT8: "add_int8", dt.INT16: "add_int16", dt.BOOL: "add_bool", dt.CHAR: "add_char", dt.INT32: "add_int32",
       dt.FLOAT32: "add_float32", dt.FLOAT64: "add_float64", dt.INT64: "add_int64", dt.BYTES: "add_bytes", dt.STRING: "add_string",
       dt.INT32_ARRAY: "add_int32_array", dt.INT64_ARRAY: "add_int64_array", dt.FLOAT32_ARRAY: "add_float32_array",
       dt.FLOAT64_ARRAY: "add_float64_array", dt.BOOL_ARRAY: "add_bool_array", dt.BYTE_ARRAY: "add_byte_array"}


def encode(e, new):
    """Cây parse_fbx → cây encode_bin; `new` = {id(phần tử): mảng thay}."""
    out = encode_bin.FBXElem(e.id)
    for i, (v, t) in enumerate(zip(e.props, e.props_type)):
        getattr(out, ADD[t])(new[id(e)] if i == 0 and id(e) in new else v)
    for c in e.elems:
        if c is not None:
            out.elems.append(encode(c, new))
    return out


def child(e, name):
    return next((c for c in e.elems if c is not None and c.id == name), None)


def same(a, b):
    if a.id != b.id or bytes(a.props_type) != bytes(b.props_type) or len(a.elems) != len(b.elems):
        return False
    for x, y in zip(a.props, b.props):
        if (np.asarray(x) != np.asarray(y)).any() if hasattr(x, "__len__") and not isinstance(x, (bytes, str)) else x != y:
            return False
    return all(same(x, y) for x, y in zip(a.elems, b.elems) if x is not None)
