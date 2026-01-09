import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  // Read component index
  int componentFileSize = readUint32BE(bytes, len - 4);
  int libraryCount = readUint32BE(bytes, len - 8);
  
  List<int> libraryOffsets = [];
  int pos = len - 8 - (libraryCount * 4);
  for (int i = 0; i < libraryCount; i++) {
    libraryOffsets.add(readUint32BE(bytes, pos + i * 4));
  }
  
  print('Component file size: $componentFileSize');
  print('Library count: $libraryCount');
  print('First library offset: ${libraryOffsets.first}');
  print('Last library offset: ${libraryOffsets.last}');
  
  // Find where libraries end by looking at what's AFTER last library offset
  // Actually, the component index has ONE MORE offset after libraries = end of libraries
  int libOffsetsBase = len - 8 - ((libraryCount + 1) * 4); // +1 for end marker
  int endOfLibraries = readUint32BE(bytes, len - 8 - 4); // last offset in array
  
  print('\nEnd of libraries marker: $endOfLibraries');
  
  // Read source table count (before library offsets)
  int sourceTableCountPos = len - 8 - ((libraryCount + 1) * 4) - 4;
  int sourceTableCount = readUint32BE(bytes, sourceTableCountPos);
  print('\nValue before library offsets: $sourceTableCount');
  
  // Actually the component index structure from end is:
  // [componentFileSizeInBytes:UInt32]
  // [libraryCount:UInt32]
  // [libraryOffsets[libraryCount+1]:UInt32[]]  <- includes end offset
  // [sourceRefsCount:UInt32]
  // [sourceRefsOffsets[sourceRefsCount+1]:UInt32[]]
  // ... more fields
  
  // Read more fields backwards
  print('\n=== Component Index Structure (backwards) ===');
  int p = len - 4;
  print('offset $p: ${readUint32BE(bytes, p)} (componentFileSizeInBytes)');
  p -= 4;
  print('offset $p: ${readUint32BE(bytes, p)} (libraryCount)');
  
  // Skip library offsets
  p = len - 8 - ((libraryCount + 1) * 4);
  print('\n--- After library offsets, at offset $p ---');
  
  for (int i = 0; i < 20; i++) {
    int val = readUint32BE(bytes, p - i * 4);
    print('offset ${p - i * 4}: $val');
  }
  
  // What's at end of libraries?
  int afterLibs = libraryOffsets.last;
  print('\n=== Data at end of libraries ($afterLibs) ===');
  print('Bytes: ${bytes.sublist(afterLibs, afterLibs + 30)}');
  
  // Try parsing as URI table  
  // URI table: UInt32 count, then entries
  // Each entry seems to be: UInt30 length, UTF8 bytes
  print('\n=== Parsing URI table ===');
  int uriPos = afterLibs;
  
  // First 4 bytes might be a UInt32BE count OR start of UInt30 encoding
  // Let's check: [0, 0, 0, 247] = 247 as UInt32BE, but 0 as first UInt30
  int firstBytes = readUint32BE(bytes, uriPos);
  print('First UInt32BE at $uriPos: $firstBytes');
  
  // Actually based on the earlier output [0, 0, 0, 247, 75, 102, 105, ...]
  // This looks like: 4 zeros (padding?), then 247 (string length), then 75='K' but wait 247 != 'K'
  // Let me check: 247 in binary is 11110111, so in UInt30: top bits 11 = 4 byte value
  // So the first UInt30 starting at offset 3645130 would be:
  // byte 0: 0x00 (top bit 0) -> value = 0, 1 byte
  // byte 1: 0x00 -> value = 0, 1 byte  
  // byte 2: 0x00 -> value = 0, 1 byte
  // byte 3: 0xF7 (247, top bits 11) -> 4-byte value
  // So it reads 3 zeros, then the string length
  
  // Let's try parsing UInt30 sequence
  int uPos = afterLibs;
  var r1 = readUInt30(bytes, uPos); uPos = r1.end;
  print('UInt30 #1: ${r1.value} (from ${r1.end - r1.bytes} to ${r1.end})');
  
  var r2 = readUInt30(bytes, uPos); uPos = r2.end;
  print('UInt30 #2: ${r2.value} (from ${r2.end - r2.bytes} to ${r2.end})');
  
  var r3 = readUInt30(bytes, uPos); uPos = r3.end;
  print('UInt30 #3: ${r3.value} (from ${r3.end - r3.bytes} to ${r3.end})');
  
  var r4 = readUInt30(bytes, uPos); uPos = r4.end;
  print('UInt30 #4: ${r4.value} (from ${r4.end - r4.bytes} to ${r4.end})');
  
  // If r4 is a string length, try reading the string
  if (r4.value > 0 && r4.value < 500) {
    String str = String.fromCharCodes(bytes.sublist(uPos, uPos + r4.value));
    print('String (${r4.value} chars): "$str"');
  }
}

int readUint32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
}

({int value, int bytes, int end}) readUInt30(Uint8List bytes, int offset) {
  int b = bytes[offset];
  if ((b & 0x80) == 0) {
    return (value: b, bytes: 1, end: offset + 1);
  } else if ((b & 0xC0) == 0x80) {
    int val = ((b & 0x3F) << 8) | bytes[offset + 1];
    return (value: val, bytes: 2, end: offset + 2);
  } else {
    int val = ((b & 0x3F) << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
    return (value: val, bytes: 4, end: offset + 4);
  }
}
