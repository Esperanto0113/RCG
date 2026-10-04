import numpy as np

TRACE = False


# 프로그램 작성 (1): 선택 정렬
def selectionSort(A, reverse=False):
    B = list(A)

    for end in range(len(B) - 1, 0, -1):
        selected = 0

        for j in range(1, end + 1):
            if TRACE:
                print(f"비교: {B[j]}와 현재 선택값 {B[selected]}")

            if (B[j] < B[selected]) if reverse else (B[j] > B[selected]):
                selected = j

        B[selected], B[end] = B[end], B[selected]

        if TRACE:
            print(f"교환 인덱스 {selected}, {end} -> {B}")
            print(f"{len(B) - end}회차: {B}")

    return B


# 프로그램 작성 (1): 버블 정렬
def bubbleSort(A, reverse=False):
    B = list(A)

    for end in range(len(B) - 1, 0, -1):
        for j in range(end):
            if TRACE:
                print(f"비교: {B[j]}와 {B[j + 1]}")

            if (B[j] < B[j + 1]) if reverse else (B[j] > B[j + 1]):
                B[j], B[j + 1] = B[j + 1], B[j]

                if TRACE:
                    print(f"교환 -> {B}")

        if TRACE:
            print(f"{len(B) - end}회차: {B}")

    return B


# 프로그램 작성 (1): 삽입 정렬
def insertionSort(A, reverse=False):
    B = list(A)

    for i in range(1, len(B)):
        key = B[i]
        j = i - 1

        while j >= 0:
            if TRACE:
                print(f"비교: 앞부분의 {B[j]}와 삽입할 {key}")

            move = B[j] < key if reverse else B[j] > key

            if not move:
                break

            B[j + 1] = B[j]

            if TRACE:
                print(
                    f"오른쪽 이동 -> {B} "
                    f"(삽입값 {key}는 별도 보관)"
                )

            j -= 1

        B[j + 1] = key

        if TRACE:
            print(f"{key} 삽입, {i}회차: {B}")

    return B


def main():
    global TRACE

    np.random.seed(42)

    # 프로그램 작성 (2): 난수 30개 정렬
    data = np.random.randint(-99, 100, size=30).tolist()
    print("정렬 전:", data)

    for sort in (selectionSort, bubbleSort, insertionSort):
        print(f"\n{sort.__name__}")
        print("오름차순:", sort(data))
        print("내림차순:", sort(data, reverse=True))

        assert sort(data) == sorted(data)
        assert sort(tuple(data), reverse=True) == sorted(
            data, reverse=True
        )

    # 프로그램 작성 (3): 난수 10개 비교·변경 과정
    small = np.random.randint(-99, 100, size=10).tolist()
    print("\n과정 관찰용 10개:", small)

    TRACE = True

    for sort in (selectionSort, bubbleSort, insertionSort):
        print(f"\n=== {sort.__name__} ===")
        print("초기:", small)
        print("최종:", sort(small))


if __name__ == "__main__":
    main()
