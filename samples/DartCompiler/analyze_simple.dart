import 'dart:io';
import 'dart:typed_data';

int readUInt32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | 
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

int readUInt30(Uint8List bytes, int offset, List<int> newOffset) {
  var b = bytes[offset];
  if ((b & 0x80) == 0) {
    newOffset[0] = offset + 1;
    return b;
  }
  if ((b & 0x40) == 0) {
    newOffset[0] = offset + 2;
    return (b & 0x3F) << 8 | bytes[offset + 1];
  }
  newOffset[0] = offset + 4;
  return (b & 0x3F) << 24 | bytes[offset + 1] << 16 | 
         bytes[offset + 2] << 8 | bytes[offset + 3];
}

void main() {
  var file = File('bin/Debug/net8.0/dart/hello.dill');
  var bytes = file.readAsBytesSync();
  var uint8 = Uint8List.fromList(bytes);
  var length = bytes.length;
  
  print('File size: $length\n');
  
  // Read from end - just the basic structure
  var componentFileSize = readUInt32BE(uint8, length - 4);
  var libraryCount = readUInt32BE(uint8, length - 8);
  
  print('Component file size: $componentFileSize');
  print('Library count: $libraryCount');
  
  // Read library offsets
  var libraryOffsets = <int>[];
  var libOffsetsStart = length - 8 - libraryCount * 4;
  for (int i = 0; i < libraryCount; i++) {
    libraryOffsets.add(readUInt32BE(uint8, libOffsetsStart + i * 4));
  }
  
  print('Library offsets: first=${libraryOffsets[0]}, last=${libraryOffsets.last}');
  print('Library offsets table starts at: $libOffsetsStart');
  
  // The component index is immediately before libraryOffsets
  // Let's dump the raw bytes before the library offsets table
  print('\n=== Bytes before library offsets ===');
  var start = libOffsetsStart - 200;
  if (start < 0) start = 0;
  
  print('Showing bytes from $start to $libOffsetsStart:');
  for (int i = start; i < libOffsetsStart; i += 16) {
    var hex = <String>[];
    var ascii = <String>[];
    for (int j = i; j < i + 16 && j < libOffsetsStart; j++) {
      hex.add(bytes[j].toRadixString(16).padLeft(2, '0'));
      ascii.add(bytes[j] >= 32 && bytes[j] < 127 ? String.fromCharCode(bytes[j]) : '.');
    }
    print('${i.toRadixString(16).padLeft(8, '0')}: ${hex.join(' ')}  ${ascii.join('')}');
  }
  
  // Look for string data - strings should be readable
  // The string table offset should point to where strings are
  // Let's look for "main" or other recognizable strings
  print('\n=== Looking for main() function ===');
  
  // Find "main" in the file
  var mainBytes = "main".codeUnits;
  for (int i = 0; i < length - 4; i++) {
    if (bytes[i] == mainBytes[0] && 
        bytes[i+1] == mainBytes[1] && 
        bytes[i+2] == mainBytes[2] && 
        bytes[i+3] == mainBytes[3]) {
      // Check if this is in a string (should have length prefix)
      print('Found "main" at offset $i');
      // Show context
      var ctx = bytes.sublist((i-10).clamp(0, length), (i+14).clamp(0, length));
      print('Context: ${ctx.map((b) => b.toRadixString(16).padLeft(2, '0')).join(' ')}');
      print('ASCII: ${ctx.map((b) => b >= 32 && b < 127 ? String.fromCharCode(b) : '.').join('')}');
      
      // Only show first few occurrences
      if (i > 10000) break;
    }
  }
  
  // Try reading from user library (last one)
  print('\n=== User library analysis ===');
  var userLibOffset = libraryOffsets.last;
  print('User library offset: $userLibOffset');
  
  // Read library structure
  var pos = [userLibOffset];
  var flags = bytes[pos[0]];
  pos[0]++;
  print('Flags: 0x${flags.toRadixString(16)}');
  
  var langMajor = readUInt30(uint8, pos[0], pos);
  var langMinor = readUInt30(uint8, pos[0], pos);
  print('Language version: $langMajor.$langMinor');
  
  var canonRef = readUInt30(uint8, pos[0], pos);
  print('Canonical name ref: $canonRef');
  
  var nameRef = readUInt30(uint8, pos[0], pos);
  print('Name ref: $nameRef');
  
  // Read problems offset
  var problemsOffset = readUInt30(uint8, pos[0], pos);
  print('Problems offset: $problemsOffset');
  
  // Annotations length  
  var annotLen = readUInt30(uint8, pos[0], pos);
  print('Annotations: $annotLen');
  
  // Dependencies
  var deps = readUInt30(uint8, pos[0], pos);
  print('Dependencies: $deps');
}
