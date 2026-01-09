import 'dart:io';
import 'dart:typed_data';

int readUInt32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | 
         (bytes[offset + 2] << 8) | bytes[offset + 3];
}

void main() {
  var file = File('bin/Debug/net8.0/dart/hello.dill');
  var bytes = file.readAsBytesSync();
  var uint8 = Uint8List.fromList(bytes);
  var length = bytes.length;
  
  // Read from end
  var componentFileSize = readUInt32BE(uint8, length - 4);
  var libraryCount = readUInt32BE(uint8, length - 8);
  var libOffsetsStart = length - 8 - libraryCount * 4;
  
  print('Library count: $libraryCount');
  print('Library offsets start: $libOffsetsStart');
  
  // Read what's right before library offsets
  // According to Kernel binary format v125:
  // ComponentIndex {
  //   UInt32[] libraryOffsets (at known position)
  //   UInt32 libraryCount
  //   UInt32 componentFileSize
  // }
  // 
  // Before libraryOffsets we have fixed-size index fields
  
  // Let's read the 10 UInt32 values before library offsets
  print('\n=== Values before library offsets (reading as UInt32 BE) ===');
  var pos = libOffsetsStart;
  for (int i = 1; i <= 12; i++) {
    pos -= 4;
    var val = readUInt32BE(uint8, pos);
    print('[-$i] at $pos: $val (0x${val.toRadixString(16)})');
  }
  
  // The ComponentIndex structure is:
  // - binaryOffsetForSourceTable
  // - binaryOffsetForCanonicalNames
  // - binaryOffsetForStringTable
  // etc.
  
  // Let's interpret these:
  print('\n=== Interpreted component index ===');
  pos = libOffsetsStart;
  
  // Read backwards in the expected order
  // (reading in reverse of what was written)
  
  // Just before library offsets should be source table related data
  // Let me dump raw values and figure out the structure
  
  // Actually, let's look at what the last library ends at
  // Library 20 (user code) is at offset 3643884
  // It should end somewhere before the next table begins
  
  var lastLibOffset = readUInt32BE(uint8, libOffsetsStart + (libraryCount - 1) * 4);
  print('\nLast library offset: $lastLibOffset');
  
  // Find where readable data ends (before string table begins)
  // String table should contain "main", "print", etc.
  
  // Find "print" which is a common function name
  var printStr = "print".codeUnits;
  for (int i = length - 1; i >= lastLibOffset; i--) {
    if (bytes[i] == printStr[0] && i + 4 < length &&
        bytes[i+1] == printStr[1] && bytes[i+2] == printStr[2] &&
        bytes[i+3] == printStr[3] && bytes[i+4] == printStr[4]) {
      print('Found "print" at offset $i');
      // Look for string table start before this
      break;
    }
  }
  
  // The string table starts with UInt30 count
  // Let's try to find it by looking for a reasonable string count
  // followed by string lengths
  
  print('\n=== Searching for string table ===');
  // Start searching from around 2/3 into the file
  var searchStart = length ~/ 2;
  
  for (int i = searchStart; i < libOffsetsStart - 100; i++) {
    // Try to interpret as string table start
    var b = bytes[i];
    int count;
    int nextPos;
    
    if ((b & 0x80) == 0) {
      count = b;
      nextPos = i + 1;
    } else if ((b & 0x40) == 0) {
      count = (b & 0x3F) << 8 | bytes[i + 1];
      nextPos = i + 2;
    } else {
      count = (b & 0x3F) << 24 | bytes[i + 1] << 16 | bytes[i + 2] << 8 | bytes[i + 3];
      nextPos = i + 4;
    }
    
    // Check if this could be a string table (reasonable count, valid strings)
    if (count > 100 && count < 50000) {
      // Try to read first string
      var strLenByte = bytes[nextPos];
      int strLen;
      int strStart;
      
      if ((strLenByte & 0x80) == 0) {
        strLen = strLenByte;
        strStart = nextPos + 1;
      } else if ((strLenByte & 0x40) == 0) {
        strLen = (strLenByte & 0x3F) << 8 | bytes[nextPos + 1];
        strStart = nextPos + 2;
      } else {
        continue;
      }
      
      if (strLen == 0) {
        // Empty first string is valid (often used)
        // Check second string
        var str2LenByte = bytes[strStart];
        int str2Len;
        
        if ((str2LenByte & 0x80) == 0) {
          str2Len = str2LenByte;
        } else if ((str2LenByte & 0x40) == 0) {
          str2Len = (str2LenByte & 0x3F) << 8 | bytes[strStart + 1];
        } else {
          continue;
        }
        
        if (str2Len > 0 && str2Len < 100) {
          print('Possible string table at offset $i: count=$count, first string len=$strLen, second=$str2Len');
          
          // Read a few strings to validate
          var pos2 = strStart;
          for (int j = 0; j < 5 && pos2 < libOffsetsStart; j++) {
            var len = bytes[pos2];
            if ((len & 0x80) != 0) {
              if ((len & 0x40) == 0) {
                len = (len & 0x3F) << 8 | bytes[pos2 + 1];
                pos2 += 2;
              } else {
                break;
              }
            } else {
              pos2++;
            }
            
            var str = String.fromCharCodes(bytes.sublist(pos2, pos2 + len));
            print('  String $j: "$str"');
            pos2 += len;
          }
          
          if (i > searchStart + 100000) break; // Stop after finding first candidate
        }
      }
    }
  }
}
