# Synthetic LZMA fixture

`pattern-2mib.lzma.b64` encodes five bytes of LZMA1 properties followed by
a raw LZMA1 stream of the 2 MiB sequence `0, 1, ..., 255` repeated 8192
times. It contains no game assets. The test constructs the UnityFS header and
checks the decoded hash independently.

The fixture can be reproduced using the Python standard library (no packages):

```python
import base64
import lzma
import struct

data = bytes(range(256)) * 8192
compressed = lzma.compress(
    data,
    format=lzma.FORMAT_RAW,
    filters=[dict(id=lzma.FILTER_LZMA1, dict_size=65536, lc=3, lp=0, pb=2)],
)
properties = bytes([0x5D]) + struct.pack("<I", 65536)
print(base64.b64encode(properties + compressed).decode("ascii"))
```